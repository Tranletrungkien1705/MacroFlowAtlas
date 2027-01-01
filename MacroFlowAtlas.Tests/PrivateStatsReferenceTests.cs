using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using VinaCore.Core.Copilot;
using Xunit;

namespace MacroFlowAtlas.Tests;

// Native Program + native JwtBearer, signed ephemeral fixture RSA, fake central transport only.
// Tests require isolated SQLite and no production connection env. No actual SSO, data or jobs.
public sealed class PrivateStatsReferenceTests
{
    private const string Issuer = "https://sso-fixture.invalid";
    private const string Actor = "00000000-0000-4000-8000-000000000501";
    private const string Sid = "00000000-0000-4000-8000-000000000502";
    private const string Other = "00000000-0000-4000-8000-000000000503";
    private const string Tenant = "FX-TENANT";
    private const string Client = "FX-ACCESS-CLIENT";
    private const string Origin = "https://review-fixture.invalid";
    private const string Prefix = "/api/v1/private-source-references";
    private const string Manifest = Prefix + "/fx-stock/manifest";
    private const string Cell = Prefix + "/fx-stock/series/77/localities/99001";
    private const string PackJson = """
        {"schema":"atlas-private-source-reference.v1","synthetic":true,"rights":"synthetic-only","id":"fx-stock",
        "source":{"title":"Synthetic stats only","url":"https://source-example.invalid/stock","pdfSha256":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","publicationDate":"2026-11-01"},
        "geography":{"provinceCode":"99","edition":"SYNTHETIC_QD19_PLAN","validFrom":"2025-07-01","directorySha256":"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb","recastStatus":"method-not-verified"},
        "localities":[{"code":"99001","label":"Synthetic ward A"},{"code":"99002","label":"Synthetic commune B"}],
        "series":[{"tableNo":77,"measure":"employees_active_enterprises_with_business_outcomes","scope":"employees_active_enterprises_with_business_outcomes","period":"2024","referenceDate":"2024-12-31","status":"as_published","unit":"person","cells":[{"value":12,"presence":"observed","pdfPageOneBased":11,"printedPage":8},{"value":7,"presence":"observed","pdfPageOneBased":12,"printedPage":9}]},
        {"tableNo":116,"measure":"employees_nonfarm_individual_business_establishments","scope":"employees_nonfarm_individual_business_establishments","period":"2025","referenceDate":"2025-12-31","status":"preliminary","unit":"person","cells":[{"value":0,"presence":"observed","pdfPageOneBased":21,"printedPage":18},{"value":null,"presence":"not_reported","pdfPageOneBased":22,"printedPage":19}]}]}
        """;

    private sealed class Central : HttpMessageHandler
    {
        internal int SessionCalls, UserInfoCalls;
        internal string Mode = "active";
        internal string? ExpectedToken;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            Assert.Equal(HttpMethod.Get, req.Method);
            Assert.Equal(Issuer, req.RequestUri!.GetLeftPart(UriPartial.Authority));
            Assert.True(req.Headers.CacheControl?.NoStore == true);
            if (req.RequestUri.AbsolutePath == "/api/auth/session-status")
            {
                SessionCalls++;
                Assert.Equal($"?uid={Actor}&sid={Sid}", req.RequestUri.Query);
                Assert.Null(req.Headers.Authorization);
                if (Mode == "timeout") await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                if (Mode == "down") throw new HttpRequestException("synthetic outage");
                if (Mode == "redirect") return new(HttpStatusCode.Redirect) { Headers = { Location = new Uri("https://forbidden.invalid/") } };
                if (Mode == "oversize") return Json(new string('x', 8193));
                return Json(Mode switch
                {
                    "revoked" => """{"active":false,"reason":"session_revoked"}""",
                    "missing" => """{}""",
                    "string" => """{"active":"true"}""",
                    "duplicate" => """{"active":false,"active":true}""",
                    _ => """{"active":true}"""
                });
            }
            Assert.Equal("/oauth/userinfo", req.RequestUri.AbsolutePath);
            Assert.Empty(req.RequestUri.Query);
            UserInfoCalls++;
            Assert.Equal("Bearer", req.Headers.Authorization?.Scheme);
            Assert.Equal(ExpectedToken, req.Headers.Authorization?.Parameter);
            return Json(JsonSerializer.Serialize(new
            {
                sub = Mode == "different-actor" ? Other : Actor,
                tenant = Mode == "different-tenant" ? "FX-OTHER" : Tenant,
                roles = Mode == "role-revoked" ? new[] { "User" } : Mode == "ambiguous-role" ? new[] { "MacroAnalyst", "User" } : new[] { "MacroAnalyst" }
            }));
        }
        private static HttpResponseMessage Json(string data) => new(HttpStatusCode.OK)
        { Content = new StringContent(data, Encoding.UTF8, "application/json") };
    }

    private sealed class RejectFactory : IHttpClientFactory
    {
        internal int Attempts;
        public HttpClient CreateClient(string name) => new(new RejectHandler(this));
        private sealed class RejectHandler(RejectFactory owner) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            { Interlocked.Increment(ref owner.Attempts); throw new HttpRequestException("unexpected inherited transport"); }
        }
    }

    private sealed class Host : IAsyncDisposable
    {
        internal readonly RSA Key = RSA.Create(2048);
        internal readonly Central Fake = new();
        internal readonly RejectFactory Rejected = new();
        internal readonly string Root = Path.Combine(Path.GetTempPath(), $"atlas-private-fx-{Guid.NewGuid():N}");
        internal string FilePath => Path.Combine(Root, "stock.json");
        internal WebApplicationFactory<Program> Factory { get; }
        internal HttpClient Browser { get; }
        internal IConfiguration Config => Factory.Services.GetRequiredService<IConfiguration>();

        internal Host(bool enabled)
        {
            Assert.Null(Environment.GetEnvironmentVariable("CONNECTION_STRING"));
            Assert.Null(Environment.GetEnvironmentVariable("DATABASE_URL"));
            Directory.CreateDirectory(Root);
            File.WriteAllText(FilePath, PackJson, new UTF8Encoding(false));
            var issuerKey = new RsaSecurityKey(Key) { KeyId = "fx-rsa" };
            var fakeMetadata = new OpenIdConnectConfiguration { Issuer = Issuer };
            fakeMetadata.SigningKeys.Add(issuerKey);
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={Path.Combine(Root, "test.db")}",
                ["PrivateStatsReference:Enabled"] = enabled ? "true" : "false",
                ["PrivateStatsReference:PrivateUseReviewed"] = "true",
                ["PrivateStatsReference:PackId"] = "fx-stock",
                ["PrivateStatsReference:PrivateRoot"] = Root,
                ["PrivateStatsReference:PackFile"] = FilePath,
                ["PrivateStatsReference:PackSha256"] = Sha(FilePath),
                ["PrivateStatsReference:SourceSha256"] = new string('a', 64),
                ["PrivateStatsReference:DirectorySha256"] = new string('b', 64),
                ["PrivateStatsReference:AllowedOrigins:0"] = Origin,
                ["PrivateStatsReference:Grants:0:Tenant"] = Tenant,
                ["PrivateStatsReference:Grants:0:ActorId"] = Actor,
                ["PrivateStatsReference:Grants:0:ClientId"] = Client,
                ["PrivateStatsReference:Grants:0:Role"] = "MacroAnalyst"
            };
            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.UseSetting("ConnectionStrings:DefaultConnection", settings["ConnectionStrings:DefaultConnection"]);
                b.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(settings));
                b.ConfigureTestServices(services =>
                {
                    services.RemoveAll<PrivateStatsReferenceCentral>();
                    services.AddSingleton(new PrivateStatsReferenceCentral(Issuer, Fake));
                    services.RemoveAll<IHttpClientFactory>();
                    services.AddSingleton<IHttpClientFactory>(Rejected);
                    foreach (var hosted in services.Where(x => x.ServiceType == typeof(IHostedService) &&
                        x.ImplementationType?.Name == "VinaMeshRetryService").ToArray()) services.Remove(hosted);
                    services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
                    {
                        // Only replace OIDC discovery/signing authority with ephemeral test key.
                        // Preserve actual Program's cookie-vs-header handler, scheme, and auth callbacks.
                        o.Authority = null; o.MetadataAddress = null;
                        o.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(fakeMetadata);
                        o.TokenValidationParameters.ValidIssuer = Issuer;
                        o.TokenValidationParameters.IssuerSigningKey = issuerKey;
                        o.TokenValidationParameters.ValidateIssuerSigningKey = true;
                    });
                });
            });
            Browser = Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        }

        internal string Token(string? key = null, object? value = null, bool badSignature = false)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var p = new JwtPayload
            {
                ["iss"] = Issuer, ["sub"] = Actor, ["sid"] = Sid, ["tenant"] = Tenant, ["client_id"] = Client,
                ["aud"] = Client, ["scope"] = "openid profile email roles tenant api", ["role"] = "MacroAnalyst",
                ["app_access"] = "MACROFLOWATLAS", ["nbf"] = now - 10, ["exp"] = now + 600
            };
            if (key is not null) { if (value is null) p.Remove(key); else p[key] = value; }
            using var bad = badSignature ? RSA.Create(2048) : null;
            var signer = new RsaSecurityKey(bad ?? Key) { KeyId = "fx-rsa" };
            return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(new JwtHeader(
                new SigningCredentials(signer, SecurityAlgorithms.RsaSha256)), p));
        }

        internal async Task<(int Status, string Body)> Ask(string route, string? token = null, string? cookie = null,
            string? origin = null, HttpMethod? method = null, string? site = null)
        {
            using var req = new HttpRequestMessage(method ?? HttpMethod.Get, route);
            if (token is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (cookie is not null) req.Headers.TryAddWithoutValidation("Cookie", cookie);
            if (origin is not null) req.Headers.TryAddWithoutValidation("Origin", origin);
            if (site is not null) req.Headers.TryAddWithoutValidation("Sec-Fetch-Site", site);
            Fake.ExpectedToken = token ?? cookie?.Split('=', 2).Last();
            using var result = await Browser.SendAsync(req);
            Assert.True(result.Headers.CacheControl?.NoStore == true);
            Assert.True(result.Headers.CacheControl?.Private == true);
            Assert.Contains("Authorization", result.Headers.Vary);
            Assert.Contains("Cookie", result.Headers.Vary);
            Assert.False(result.Headers.Contains("X-MacroCache"));
            Assert.False(result.Headers.Contains("Access-Control-Allow-Origin"));
            Assert.False(result.Headers.Contains("Set-Cookie"));
            var body = await result.Content.ReadAsStringAsync();
            Assert.DoesNotContain(Root, body);
            Assert.DoesNotContain(Actor, body);
            Assert.DoesNotContain(Sid, body);
            if (token is not null) Assert.DoesNotContain(token, body);
            if (result.StatusCode != HttpStatusCode.OK) Assert.Empty(body);
            return ((int)result.StatusCode, body);
        }

        internal void SetPack(string raw)
        {
            File.WriteAllText(FilePath, raw, new UTF8Encoding(false));
            Config["PrivateStatsReference:PackSha256"] = Sha(FilePath);
        }
        private static string Sha(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        public async ValueTask DisposeAsync()
        {
            Browser.Dispose();
            await Factory.DisposeAsync();
            Key.Dispose();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            var full = Path.GetFullPath(Root);
            var temp = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
            if (Path.GetDirectoryName(full) == temp && Path.GetFileName(full).StartsWith("atlas-private-fx-", StringComparison.Ordinal) &&
                Directory.Exists(full) && (File.GetAttributes(full) & FileAttributes.ReparsePoint) == 0)
            {
                foreach (var name in new[] { "stock.json", "test.db", "test.db-wal", "test.db-shm", "test.db-journal" })
                {
                    var file = Path.Combine(full, name);
                    if (File.Exists(file)) File.Delete(file);
                }
                if (!Directory.EnumerateFileSystemEntries(full).Any()) Directory.Delete(full);
            }
        }
    }

    [Fact]
    public async Task DefaultOff_AndNativeTerminalBoundary_DoesNotRefreshOrDisclose()
    {
        await using var h = new Host(enabled: false);
        var token = h.Token();
        Assert.Equal(404, (await h.Ask(Manifest)).Status);
        Assert.Equal(404, (await h.Ask(Manifest, token)).Status);
        Assert.Equal(404, (await h.Ask(Cell, token, method: HttpMethod.Post)).Status);
        Assert.Equal(0, h.Fake.SessionCalls);
        Assert.Equal(0, h.Rejected.Attempts);
        Assert.Equal(4, h.Factory.Services.GetServices<IVinaCopilotTool>().Count());
        Assert.DoesNotContain(h.Factory.Services.GetServices<EndpointDataSource>().SelectMany(x => x.Endpoints),
            x => x is RouteEndpoint re && (re.RoutePattern.RawText ?? "").Contains("private-source-references", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ExactActor_FreshCentral_ManifestSingleCellAndNoCache_AllFailuresClosed()
    {
        await using var h = new Host(enabled: true);
        var good = h.Token();
        Assert.Equal(401, (await h.Ask(Manifest)).Status);
        Assert.Equal(401, (await h.Ask(Manifest, h.Token(badSignature: true))).Status);
        Assert.Equal(401, (await h.Ask(Manifest, good, $"vc_access_token={h.Token("tenant", "FX-OTHER")}")).Status);
        Assert.Equal(401, (await h.Ask(Manifest, cookie: $"vc_access_token={good}; vc_access_token={good}")).Status);
        foreach (var (key, value) in new (string, object?)[]
        {
            ("sub", null), ("sub", Other), ("sub", Guid.Empty.ToString()), ("sid", null), ("sid", Guid.Empty.ToString()),
            ("tenant", null), ("tenant", "CHUA-GAN"), ("tenant", "FX-OTHER"), ("client_id", null), ("client_id", "OTHER-CLIENT"),
            ("aud", "OTHER-AUD"), ("aud", new[] { Client, "OTHER-AUD" }), ("scope", "openid"),
            ("role", null), ("role", "User"), ("role", "Admin"), ("role", new[] { "MacroAnalyst", "User" }),
            ("roles", new[] { "MacroAnalyst" }), ("app_access", null), ("app_access", "OTHER-APP"), ("app_access", "ALL"),
            ("exp", DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1), ("nbf", DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 30)
        })
            Assert.Equal(403, (await h.Ask(Manifest, h.Token(key, value))).Status);
        Assert.Equal(403, (await h.Ask(Manifest, good, origin: "https://attacker.invalid")).Status);
        Assert.Equal(403, (await h.Ask(Manifest, good, site: "cross-site")).Status);
        Assert.Equal(404, (await h.Ask(Manifest + "?uid=" + Other, good)).Status);
        Assert.Equal(404, (await h.Ask(Prefix + "/export", good)).Status);
        Assert.Equal(405, (await h.Ask(Cell, good, method: HttpMethod.Post)).Status);
        Assert.Equal(405, (await h.Ask(Cell, good, method: HttpMethod.Head)).Status);
        Assert.Equal(405, (await h.Ask(Cell, good, method: HttpMethod.Options)).Status);
        Assert.Equal(0, h.Fake.SessionCalls);

        var result = await h.Ask(Manifest, good, origin: Origin);
        Assert.Equal(200, result.Status);
        using (var doc = JsonDocument.Parse(result.Body))
        {
            Assert.Equal(2, doc.RootElement.GetProperty("localities").GetArrayLength());
            Assert.Equal(2, doc.RootElement.GetProperty("series").GetArrayLength());
            Assert.All(doc.RootElement.GetProperty("series").EnumerateArray(), s => Assert.False(s.TryGetProperty("cells", out _)));
        }
        var one = await h.Ask(Cell, cookie: $"vc_access_token={good}");
        Assert.Equal(200, one.Status);
        using (var doc = JsonDocument.Parse(one.Body))
        {
            Assert.Equal(12, doc.RootElement.GetProperty("literalValue").GetInt64());
            Assert.Equal(8, doc.RootElement.GetProperty("printedPage").GetInt32());
            Assert.Equal("99001", doc.RootElement.GetProperty("localityCode").GetString());
        }
        var zero = await h.Ask(Prefix + "/fx-stock/series/116/localities/99001", good);
        var unknown = await h.Ask(Prefix + "/fx-stock/series/116/localities/99002", good);
        Assert.Equal(200, zero.Status); Assert.Equal(200, unknown.Status);
        using (var z = JsonDocument.Parse(zero.Body)) Assert.Equal(0, z.RootElement.GetProperty("literalValue").GetInt64());
        using (var n = JsonDocument.Parse(unknown.Body))
        {
            Assert.Equal(JsonValueKind.Null, n.RootElement.GetProperty("literalValue").ValueKind);
            Assert.Equal("missing-not-zero", n.RootElement.GetProperty("qualifier").GetString());
        }
        Assert.Equal(4, h.Fake.SessionCalls);
        Assert.Equal(4, h.Fake.UserInfoCalls);
        Assert.Equal(404, (await h.Ask(Prefix + "/fx-stock/series/77/localities/99003", good)).Status);
        Assert.Equal(404, (await h.Ask(Prefix + "/fx-stock/series/999/localities/99001", good)).Status);
        // No positive cache: revoke immediately after successful requests.
        h.Fake.Mode = "revoked";
        Assert.Equal(403, (await h.Ask(Cell, good)).Status);
        foreach (var mode in new[] { "missing", "string", "duplicate", "redirect", "oversize", "down", "timeout" })
        {
            h.Fake.Mode = mode;
            Assert.Equal(503, (await h.Ask(Cell, good)).Status);
        }
        foreach (var mode in new[] { "different-actor", "different-tenant", "role-revoked", "ambiguous-role" })
        {
            h.Fake.Mode = mode;
            Assert.Equal(403, (await h.Ask(Cell, good)).Status);
        }
        h.Fake.Mode = "active";
        File.AppendAllText(h.FilePath, " ");
        Assert.Equal(503, (await h.Ask(Cell, good)).Status); // altered bytes, same configured digest
        foreach (var corrupt in new[]
        {
            PackJson.Replace("\"value\":12", "\"value\":\"12\""),
            PackJson.Replace("\"value\":12", "\"value\":-12"),
            PackJson.Replace("\"value\":12", "\"value\":12,\"value\":12"),
            PackJson.Replace("\"value\":12", "\"value\":12,\"raw\":\"not selected\""),
            PackJson.Replace("\"value\":null,\"presence\":\"not_reported\"", "\"value\":0,\"presence\":\"not_reported\""),
            PackJson.Replace("\"code\":\"99002\"", "\"code\":\"99001\""),
            PackJson.Replace("\"referenceDate\":\"2024-12-31\",", ""),
            PackJson.Replace("\"measure\":\"employees_active_enterprises_with_business_outcomes\"", "\"measure\":\"worker_od\""),
            PackJson.Replace("\"rights\":\"synthetic-only\"", "\"rights\":\"approved-private-reference\"")
        })
        {
            h.SetPack(corrupt);
            Assert.Equal(503, (await h.Ask(Manifest, good)).Status);
        }
        h.SetPack(PackJson);
        h.Config["PrivateStatsReference:PackFile"] = Path.Combine(h.Root, "..", Path.GetFileName(h.Root), "stock.json");
        Assert.Equal(503, (await h.Ask(Manifest, good)).Status); // noncanonical mount path
        h.Config["PrivateStatsReference:PackFile"] = h.FilePath;
        Assert.Equal(200, (await h.Ask(Manifest, good)).Status);
        Assert.Equal(0, h.Rejected.Attempts); // inherited global silent refresh transport never called
    }
}
