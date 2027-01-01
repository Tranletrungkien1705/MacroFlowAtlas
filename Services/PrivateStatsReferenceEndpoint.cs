using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace MacroFlowAtlas.Services;

internal sealed class PrivateStatsReferenceSettings
{
    public bool Enabled { get; set; }
    public bool PrivateUseReviewed { get; set; }
    public string PackId { get; set; } = "";
    public string PrivateRoot { get; set; } = "";
    public string PackFile { get; set; } = "";
    public string PackSha256 { get; set; } = "";
    public string SourceSha256 { get; set; } = "";
    public string DirectorySha256 { get; set; } = "";
    public string[] AllowedOrigins { get; set; } = [];
    public ActorGrant[] Grants { get; set; } = [];

    public sealed class ActorGrant
    {
        public string Tenant { get; set; } = "";
        public string ActorId { get; set; } = "";
        public string ClientId { get; set; } = "";
        public string Role { get; set; } = "";
    }

    internal static bool AllowedRole(string? role) => role is "Admin" or "SuperAdmin" or "MacroAnalyst";
    internal static bool ValidTenant(string? tenant) => SafeId(tenant) && !string.Equals(tenant, "CHUA-GAN", StringComparison.OrdinalIgnoreCase);
    private static bool SafeId(string? v) => v is { Length: > 0 and <= 128 } && v == v.Trim() &&
        !v.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is ',' or ';' or '<' or '>');
    internal static bool IsNonzeroGuid(string? text, out Guid guid) => Guid.TryParseExact(text, "D", out guid) && guid != Guid.Empty;

    internal bool IsReady()
    {
        if (!Enabled || !PrivateUseReviewed || !PrivateStatsReferenceStore.Slug(PackId) ||
            !PrivateStatsReferenceStore.IsHash(PackSha256) || !PrivateStatsReferenceStore.IsHash(SourceSha256) ||
            !PrivateStatsReferenceStore.IsHash(DirectorySha256) || string.IsNullOrWhiteSpace(PrivateRoot) ||
            string.IsNullOrWhiteSpace(PackFile) || AllowedOrigins is null || Grants is null ||
            AllowedOrigins.Length is < 1 or > 32 || Grants.Length is < 1 or > 100) return false;
        if (!AllowedOrigins.All(o => PrivateStatsReferenceStore.HttpsPublicUrl(o) &&
            Uri.TryCreate(o, UriKind.Absolute, out var u) && u.GetLeftPart(UriPartial.Authority) == o)) return false;
        var identities = new HashSet<(string, Guid, string, string)>();
        return Grants.All(g => g is not null && ValidTenant(g.Tenant) && IsNonzeroGuid(g.ActorId, out var actor) &&
            SafeId(g.ClientId) && AllowedRole(g.Role) && identities.Add((g.Tenant, actor, g.ClientId, g.Role)));
    }
}

internal sealed record PrivateStatsReferenceActor(Guid Sub, Guid Sid, string Tenant, string ClientId, string Role);

// Native MiniSSO session-status is fail-open elsewhere in the platform; this dedicated
// reader uses the same exact native issuer, no alternate hosts, no redirects or caches.
public sealed class PrivateStatsReferenceCentral : IDisposable
{
    private readonly HttpClient _client;
    internal string? Authority { get; }
    internal enum Decision { Active, Denied, Unverifiable }

    public PrivateStatsReferenceCentral(string nativeAuthority, HttpMessageHandler? handler = null)
    {
        if (PrivateStatsReferenceStore.HttpsPublicUrl(nativeAuthority) &&
            Uri.TryCreate(nativeAuthority, UriKind.Absolute, out var uri) && uri.AbsolutePath == "/")
            Authority = uri.GetLeftPart(UriPartial.Authority);
        _client = new HttpClient(handler ?? new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            MaxResponseHeadersLength = 16,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        }) { Timeout = Timeout.InfiniteTimeSpan };
    }

    internal async Task<Decision> CheckAsync(PrivateStatsReferenceActor actor, string validatedToken, CancellationToken cancellation)
    {
        if (Authority is null) return Decision.Unverifiable;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromMilliseconds(3500));
        var ct = timeout.Token;
        try
        {
            using var sessionReq = new HttpRequestMessage(HttpMethod.Get,
                $"{Authority}/api/auth/session-status?uid={actor.Sub:D}&sid={actor.Sid:D}");
            using var session = await ReadAsync(sessionReq, ct);
            if (session is null || session.RootElement.ValueKind != JsonValueKind.Object ||
                !session.RootElement.TryGetProperty("active", out var active)) return Decision.Unverifiable;
            if (active.ValueKind == JsonValueKind.False) return Decision.Denied;
            if (active.ValueKind != JsonValueKind.True || session.RootElement.EnumerateObject().Count() != 1)
                return Decision.Unverifiable;
            // Fresh current DB tenant + roles. Signed token is forwarded only to its exact issuer,
            // not to any source host or caller-supplied URL, and never logged by this client.
            using var userReq = new HttpRequestMessage(HttpMethod.Get, $"{Authority}/oauth/userinfo");
            userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", validatedToken);
            using var user = await ReadAsync(userReq, ct);
            if (user is null || user.RootElement.ValueKind != JsonValueKind.Object) return Decision.Unverifiable;
            var info = user.RootElement;
            if (!TryString(info, "sub", out var rawSub) || !PrivateStatsReferenceSettings.IsNonzeroGuid(rawSub, out var sub) ||
                !TryString(info, "tenant", out var tenant) || !TryStrings(info, "roles", out var roles) ||
                !info.TryGetProperty("roles", out var rawRoles) || rawRoles.ValueKind != JsonValueKind.Array)
                return Decision.Unverifiable;
            return sub == actor.Sub && tenant == actor.Tenant && roles.Length == 1 && roles[0] == actor.Role
                ? Decision.Active : Decision.Denied;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException or
            JsonException or InvalidOperationException or FormatException)
        {
            return Decision.Unverifiable;
        }
    }

    private async Task<JsonDocument?> ReadAsync(HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.CacheControl = new CacheControlHeaderValue { NoStore = true, NoCache = true, MaxAge = TimeSpan.Zero };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        const int max = 8192;
        if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentLength > max ||
            response.Content.Headers.ContentType?.MediaType != "application/json") return null;
        await using var body = await response.Content.ReadAsStreamAsync(ct);
        using var buf = new MemoryStream();
        var chunk = new byte[2048];
        int n;
        while ((n = await body.ReadAsync(chunk, ct)) > 0)
        {
            if (buf.Length + n > max) return null;
            buf.Write(chunk, 0, n);
        }
        var doc = JsonDocument.Parse(buf.ToArray(), new JsonDocumentOptions { MaxDepth = 8 });
        if (PrivateStatsReferenceStore.StrictJson(doc.RootElement)) return doc;
        doc.Dispose();
        return null;
    }

    internal static bool TryString(JsonElement obj, string name, out string value)
    {
        value = "";
        if (!obj.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.String || el.GetString() is not { Length: > 0 } s)
            return false;
        value = s;
        return true;
    }

    internal static bool TryStrings(JsonElement obj, string name, out string[] values)
    {
        values = [];
        if (!obj.TryGetProperty(name, out var el)) return false;
        if (el.ValueKind == JsonValueKind.String && el.GetString() is { Length: > 0 } s)
            values = [s];
        else if (el.ValueKind == JsonValueKind.Array &&
            el.EnumerateArray().All(x => x.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(x.GetString())))
            values = el.EnumerateArray().Select(x => x.GetString()!).ToArray();
        return values.Length > 0 && values.Length <= 100 && values.Distinct(StringComparer.OrdinalIgnoreCase).Count() == values.Length;
    }

    public void Dispose() => _client.Dispose();
}

// Registered before VinaCorePlatformPipelineStartupFilter and VinaSsoGlobalRevocationStartupFilter
// to isolate these read-only routes from silent refresh, generic discovery and public cache.
internal sealed class PrivateStatsReferenceStartupFilter : Microsoft.AspNetCore.Hosting.IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Map(PrivateStatsReferenceEndpoint.Prefix, branch => branch.Run(PrivateStatsReferenceEndpoint.InvokeAsync));
        next(app);
    };
}

internal static class PrivateStatsReferenceEndpoint
{
    internal const string Prefix = "/api/v1/private-source-references";
    private const string AccessCookie = "vc_access_token";

    // Terminal, private branch before any public GET cache/static files/anonymous SPA fallback.
    // Explicit native JWT bearer authentication is mandatory; no Cookie/claims fallback scheme.
    internal static async Task InvokeAsync(HttpContext ctx)
    {
        void NoStore()
        {
            ctx.Response.Headers.CacheControl = "private, no-store, no-cache, must-revalidate";
            ctx.Response.Headers.Pragma = "no-cache";
            ctx.Response.Headers.Expires = "0";
            ctx.Response.Headers.Vary = "Authorization, Cookie, Origin";
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
            ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
            ctx.Response.Headers["X-Frame-Options"] = "DENY";
            ctx.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        }
        NoStore();
        ctx.Response.OnStarting(() => { NoStore(); return Task.CompletedTask; });
        try
        {
            var section = ctx.RequestServices.GetRequiredService<IConfiguration>().GetSection("PrivateStatsReference");
            if (!string.Equals(section["Enabled"], "true", StringComparison.OrdinalIgnoreCase))
            { ctx.Response.StatusCode = 404; return; }
            if (!HttpMethods.IsGet(ctx.Request.Method))
            { ctx.Response.Headers.Allow = "GET"; ctx.Response.StatusCode = 405; return; }
            var path = (ctx.Request.Path.Value ?? "").Split('/');
            var manifest = path.Length == 3 && path[0] == "" && path[2] == "manifest";
            var cell = path.Length == 6 && path[0] == "" && path[2] == "series" && path[4] == "localities" &&
                PrivateStatsReferenceStore.Digits(path[5], 5);
            if ((!manifest && !cell) || !PrivateStatsReferenceStore.Slug(path[1]) || ctx.Request.QueryString.HasValue)
            { ctx.Response.StatusCode = 404; return; }

            var token = ExactRequestToken(ctx);
            if (token is null || ctx.Items.ContainsKey("vc_session_revoked"))
            { ctx.Response.StatusCode = token is null ? 401 : 403; return; }
            var authenticated = await ctx.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
            if (!authenticated.Succeeded || authenticated.Principal?.Identity?.IsAuthenticated != true ||
                authenticated.Ticket?.AuthenticationScheme != JwtBearerDefaults.AuthenticationScheme ||
                !string.Equals(authenticated.Properties?.GetTokenValue("access_token"), token, StringComparison.Ordinal))
            { ctx.Response.StatusCode = 401; return; }

            var settings = section.Get<PrivateStatsReferenceSettings>();
            var central = ctx.RequestServices.GetRequiredService<PrivateStatsReferenceCentral>();
            if (settings is null || !settings.IsReady() || central.Authority is null)
            { ctx.Response.StatusCode = 503; return; }
            if (!IsAllowedOrigin(ctx, settings) || !TryAuthorizedActor(token, settings, central.Authority, out var actor))
            { ctx.Response.StatusCode = 403; return; }
            if (path[1] != settings.PackId)
            { ctx.Response.StatusCode = 404; return; }

            var check = await central.CheckAsync(actor!, token, ctx.RequestAborted);
            if (check != PrivateStatsReferenceCentral.Decision.Active)
            { ctx.Response.StatusCode = check == PrivateStatsReferenceCentral.Decision.Denied ? 403 : 503; return; }

            var packed = await PrivateStatsReferenceStore.LoadAsync(settings,
                ctx.RequestServices.GetRequiredService<IWebHostEnvironment>(), ctx.RequestAborted);
            if (packed is null) { ctx.Response.StatusCode = 503; return; }
            var p = packed.Pack;
            if (manifest)
            {
                await ctx.Response.WriteAsJsonAsync(new
                {
                    packId = p.Id, packVersionSha256 = packed.Sha256,
                    sourceVersionSha256 = p.Source.PdfSha256, sourceTitle = p.Source.Title, canonicalSourceUrl = p.Source.Url,
                    publicationDate = p.Source.PublicationDate, provinceCode = p.Geography.ProvinceCode,
                    geoEdition = p.Geography.Edition, geoValidFrom = p.Geography.ValidFrom, directoryVersionSha256 = p.Geography.DirectorySha256,
                    sourceGeographyRecastStatus = p.Geography.RecastStatus, p.Synthetic,
                    localities = p.Localities.Select(l => new { l.Code, l.Label }),
                    series = p.Series.Select(s => new { s.TableNo, s.Measure, s.Scope, s.Period, s.ReferenceDate, dataStatus = s.Status, s.Unit })
                }, ctx.RequestAborted);
                return;
            }
            if (!int.TryParse(path[3], NumberStyles.None, CultureInfo.InvariantCulture, out var tableNo) ||
                tableNo.ToString(CultureInfo.InvariantCulture) != path[3])
            { ctx.Response.StatusCode = 404; return; }
            var series = p.Series.SingleOrDefault(s => s.TableNo == tableNo);
            var row = Array.FindIndex(p.Localities, l => l.Code == path[5]);
            if (series is null || row < 0) { ctx.Response.StatusCode = 404; return; }
            var locality = p.Localities[row]; var item = series.Cells[row];
            await ctx.Response.WriteAsJsonAsync(new
            {
                packId = p.Id, packVersionSha256 = packed.Sha256,
                sourceVersionSha256 = p.Source.PdfSha256, sourceTitle = p.Source.Title, canonicalSourceUrl = p.Source.Url,
                publicationDate = p.Source.PublicationDate, tableNo = series.TableNo,
                pdfPageOneBased = item.PdfPageOneBased, printedPage = item.PrintedPage,
                provinceCode = p.Geography.ProvinceCode, localityCode = locality.Code, localityLabel = locality.Label,
                geoEdition = p.Geography.Edition, geoValidFrom = p.Geography.ValidFrom, directoryVersionSha256 = p.Geography.DirectorySha256,
                series.Measure, series.Scope, series.Period, series.ReferenceDate, dataStatus = series.Status, series.Unit,
                literalValue = item.Value, item.Presence, qualifier = item.Value.HasValue ? "source-observed" : "missing-not-zero",
                sourceGeographyRecastStatus = p.Geography.RecastStatus, p.Synthetic
            }, ctx.RequestAborted);
        }
        catch (Exception) when (!ctx.Response.HasStarted)
        {
            // Fail closed including misconfigured auth and I/O. No exception message, path, token or pack in response.
            ctx.Response.StatusCode = 503;
        }
    }

    private static bool IsAllowedOrigin(HttpContext ctx, PrivateStatsReferenceSettings settings)
    {
        var origins = ctx.Request.Headers.Origin;
        var site = ctx.Request.Headers["Sec-Fetch-Site"];
        if (site.Count > 1 || (site.Count == 1 && site[0] is not ("same-origin" or "none"))) return false;
        return origins.Count == 0 || (origins.Count == 1 && settings.AllowedOrigins.Contains(origins[0], StringComparer.Ordinal));
    }

    private static string? ExactRequestToken(HttpContext ctx)
    {
        var headers = ctx.Request.Headers.Authorization;
        if (headers.Count > 1) return null;
        string? bearer = null;
        if (headers.Count == 1)
        {
            if (headers[0] is not { } h || !h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
            bearer = h["Bearer ".Length..];
            if (!LooksLikeJwt(bearer)) return null;
        }
        // Native Program.OnMessageReceived may prefer cookie to Authorization; reject ambiguity before auth.
        var count = ctx.Request.Headers.Cookie.SelectMany(h => (h ?? "").Split(';')).Count(part =>
            string.Equals(part.Split('=', 2)[0].Trim(), AccessCookie, StringComparison.OrdinalIgnoreCase));
        if (count > 1) return null;
        ctx.Request.Cookies.TryGetValue(AccessCookie, out var cookie);
        if ((count == 1 && cookie is null) || (cookie is not null && (!LooksLikeJwt(cookie) || count != 1)) ||
            (cookie is not null && bearer is not null && cookie != bearer)) return null;
        return cookie ?? bearer;
    }

    private static bool LooksLikeJwt(string token) => token.Length is > 0 and <= 16384 && token.Count(c => c == '.') == 2 &&
        token.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');

    private static bool TryAuthorizedActor(string token, PrivateStatsReferenceSettings s, string authority,
        out PrivateStatsReferenceActor? actor)
    {
        actor = null;
        try
        {
            // Parse only the exact token already verified by the native JwtBearer scheme, to reject
            // duplicate/aliased claims before normalization and to bind audience/client/role.
            var chunks = token.Split('.');
            using var header = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(chunks[0]));
            using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(chunks[1]));
            var p = payload.RootElement;
            if (p.ValueKind != JsonValueKind.Object || header.RootElement.ValueKind != JsonValueKind.Object ||
                !PrivateStatsReferenceStore.StrictJson(p) || !PrivateStatsReferenceStore.StrictJson(header.RootElement) ||
                !PrivateStatsReferenceCentral.TryString(header.RootElement, "alg", out var alg) || alg != "RS256" ||
                p.TryGetProperty("roles", out _) || p.TryGetProperty(ClaimTypes.Role, out _)) return false;
            if (!PrivateStatsReferenceCentral.TryString(p, "sub", out var sub) || !PrivateStatsReferenceSettings.IsNonzeroGuid(sub, out var uid) ||
                !PrivateStatsReferenceCentral.TryString(p, "sid", out var sid) || !PrivateStatsReferenceSettings.IsNonzeroGuid(sid, out var session) ||
                !PrivateStatsReferenceCentral.TryString(p, "iss", out var issuer) || issuer != authority ||
                !PrivateStatsReferenceCentral.TryString(p, "tenant", out var tenant) || !PrivateStatsReferenceSettings.ValidTenant(tenant) ||
                !PrivateStatsReferenceCentral.TryString(p, "client_id", out var client) ||
                !PrivateStatsReferenceCentral.TryStrings(p, "aud", out var aud) || aud.Length != 1 || aud[0] != client ||
                !PrivateStatsReferenceCentral.TryString(p, "scope", out var scope) || !scope.Split(' ').Contains("api", StringComparer.Ordinal) ||
                !PrivateStatsReferenceCentral.TryStrings(p, "role", out var roles) || roles.Length != 1 ||
                !PrivateStatsReferenceSettings.AllowedRole(roles[0]) ||
                !PrivateStatsReferenceCentral.TryStrings(p, "app_access", out var access)) return false;
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!p.TryGetProperty("nbf", out var nbf) || !nbf.TryGetInt64(out var start) || start > now ||
                !p.TryGetProperty("exp", out var exp) || !exp.TryGetInt64(out var end) || end <= now) return false;
            var role = roles[0];
            var all = access.Contains("ALL", StringComparer.OrdinalIgnoreCase);
            if (all ? role is not ("Admin" or "SuperAdmin") || access.Length != 1
                    : !access.Contains("MACROFLOWATLAS", StringComparer.OrdinalIgnoreCase)) return false;
            if (!s.Grants.Any(g => g.Tenant == tenant && Guid.Parse(g.ActorId) == uid && g.ClientId == client && g.Role == role))
                return false;
            actor = new(uid, session, tenant, client, role);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }
}
