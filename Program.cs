using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Hubs;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VinaCore.Core;
using VinaCore.Core.Auth;
using VinaCore.Core.Copilot;

PdfLayoutWriter.EnsureFontResolver();
JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, PrivateStatsReferenceStartupFilter>();
builder.Services.AddMemoryCache();
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.Providers.Add<BrotliCompressionProvider>();
    o.Providers.Add<GzipCompressionProvider>();
    o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "application/json", "text/plain" });
});

var portEnv = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(portEnv) && int.TryParse(portEnv, out int port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

DbUtil.ConfigureDatabase(builder.Services, builder.Configuration);
var (_, resolvedConn) = DbUtil.ResolveConnection(builder.Configuration);

// Đăng ký toàn bộ dịch vụ theo chuẩn SOLID (Dependency Inversion)
builder.Services.AddScoped<IGeoHierarchyService, GeoHierarchyService>();
builder.Services.AddScoped<IMacroFlowService, MacroFlowService>();
builder.Services.AddScoped<IServiceImpactAnalyzer, ServiceImpactAnalyzer>();
builder.Services.AddScoped<IForecastEngineService, ForecastEngineService>();
builder.Services.AddScoped<IWorldKnowledgeScannerService, WorldKnowledgeScannerService>();
builder.Services.AddScoped<IInvestmentAdvisorService, InvestmentAdvisorService>();
builder.Services.AddScoped<IIndustryTransitionService, IndustryTransitionService>();
builder.Services.AddScoped<IKnowledgeComprehensionService, KnowledgeComprehensionService>();
builder.Services.AddScoped<IProductCatalogService, ProductCatalogService>();
builder.Services.AddScoped<IIndustryLifecycleService, IndustryLifecycleService>();
builder.Services.AddScoped<IYearlyStructuralShiftService, YearlyStructuralShiftService>();
builder.Services.AddScoped<IMacroExportService, MacroExportService>();
builder.Services.AddScoped<MacroScenarioSimulatorService>();
builder.Services.AddScoped<MacroWatchlistService>();
builder.Services.AddSingleton<PublicSnapshotToken>();
builder.Services.AddScoped<BiIntelligenceService>();
builder.Services.AddSingleton<AlertEvaluationWorker>();
builder.Services.AddScoped<MonetaryYieldService>();
builder.Services.AddSingleton<GeopoliticalForecastEngine>();
builder.Services.AddSingleton<AdminAtlasService>();
builder.Services.AddSingleton<AutoScannerRuntimeState>();
builder.Services.AddSingleton<DatabaseSeedState>();
builder.Services.AddSingleton<RealtimeFeedState>();
builder.Services.AddSingleton<RealtimeMacroFeedService>();

builder.Services.AddSingleton<IVinaCopilotTool, GetYieldCurveAndCentralBankRatesTool>();
builder.Services.AddSingleton<IVinaCopilotTool, ListMacroCapitalFlowSignalsTool>();
builder.Services.AddSingleton<IVinaCopilotTool, RunMacroShockSimulationTool>();
builder.Services.AddSingleton<IVinaCopilotTool, AddWatchlistAlertDraftTool>();
builder.Services.AddVinaCorePlatform(opts =>
{
    opts.ConnectionString = resolvedConn;
    opts.SystemCode = "MacroFlowAtlas";
    opts.ResolveActor = MacroCopilotHelper.ResolveActor;
    opts.ReadOnlyPostPaths = ["/api/v1/simulator/shock", "/api/v1/monetary/simulate-shift"];
    opts.Persona = new VinaCopilotPersona(
        BotName: "MacroCopilot",
        SystemCode: "MacroFlowAtlas",
        RoleTitle: "Nhà phân tích vĩ mô · Quản lý danh mục · Admin",
        WelcomeMessage: "Xin chào! Tôi là MacroCopilot — trợ lý AI Vĩ mô & Dòng vốn Toàn cầu. Tôi có thể tra cứu đường cong lợi suất 10 nền kinh tế, liệt kê tín hiệu dòng vốn & FX Live, chạy mô phỏng cú sốc vĩ mô hoặc thêm cảnh báo Watchlist mới (qua Thẻ Xác Nhận).",
        SuggestedPrompts:
        [
            "Xem đường cong lợi suất và lãi suất NHTW 10 nền kinh tế (Fed, SBV, ECB, BOJ)",
            "Liệt kê tín hiệu dòng vốn vĩ mô, tỷ giá FX và tin tức Live mới nhất",
            "Mô phỏng cú sốc vĩ mô VN khi USD/VND +5%, cước biển +30%, thuế quan +15%",
            "Thêm cảnh báo Watchlist tỷ giá CNY/VND vượt 3600 VND"
        ],
        SystemInstruction: "Bạn là MacroCopilot của MacroFlowAtlas. Luôn trả lời bằng tiếng Việt súc tích dựa trên dữ liệu thực từ MonetaryYieldService, MacroFlowService, RealtimeFeedState, MacroScenarioSimulatorService và MacroWatchlistService.");
});

builder.Services.AddSignalR();

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService(sp => sp.GetRequiredService<RealtimeMacroFeedService>());
    builder.Services.AddHostedService(sp => sp.GetRequiredService<AlertEvaluationWorker>());
}

if (!builder.Environment.IsEnvironment("Testing") &&
    !string.Equals(Environment.GetEnvironmentVariable("ENABLE_AUTO_SCAN"), "false", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHostedService<AutoWorldBankScannerHostedService>();
}

builder.Services.AddHttpClient();

var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso-pw2f.onrender.com";
var ssoClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET") ?? string.Empty;
builder.Services.AddSingleton(_ => new PrivateStatsReferenceCentral(ssoAuthority));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.Authority = ssoAuthority;
    o.RequireHttpsMetadata = ssoAuthority.StartsWith("https", StringComparison.OrdinalIgnoreCase);
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = ssoAuthority,
        ValidateAudience = false,
        ValidateLifetime = true,
        NameClaimType = "name",
        RoleClaimType = "role"
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            if (string.IsNullOrEmpty(ctx.Token) && ctx.Request.Cookies.TryGetValue("vc_access_token", out var cookieToken))
                ctx.Token = cookieToken;
            return Task.CompletedTask;
        },
        OnTokenValidated = ctx =>
        {
            if (ctx.Principal?.Identity is ClaimsIdentity id)
            {
                var existing = id.FindAll("role").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var claim in id.FindAll("roles").Concat(id.FindAll(ClaimTypes.Role)).ToList())
                {
                    foreach (var part in claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        if (existing.Add(part))
                            id.AddClaim(new Claim("role", part));
                    }
                }
            }
            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization(options =>
{
    // SEC-05 Global FallbackPolicy: giữ công khai dashboard đọc (GET/HEAD/OPTIONS), SPA, SignalR hub,
    // /healthz và auth/consent/copilot; chặn HTTP 401 mọi API ghi/sửa/xóa (POST/PUT/PATCH/DELETE) chưa đăng nhập.
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAssertion(ctx =>
        {
            if (ctx.User.Identity?.IsAuthenticated == true) return true;
            var http = ctx.Resource as HttpContext
                ?? (ctx.Resource as Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext)?.HttpContext;
            if (http is null) return false;
            var p = http.Request.Path;
            if (!p.StartsWithSegments("/api")) return true;
            if (p.StartsWithSegments("/api/auth")
                || p.StartsWithSegments("/api/v1/auth")
                || p.StartsWithSegments("/api/v1/consent")
                || p.StartsWithSegments("/api/v1/copilot"))
                return true;
            return HttpMethods.IsGet(http.Request.Method)
                || HttpMethods.IsHead(http.Request.Method)
                || HttpMethods.IsOptions(http.Request.Method);
        })
        .Build();
});

builder.Services.AddHttpClient("WorldBank", client =>
{
    client.BaseAddress = new Uri("https://api.worldbank.org/");
    client.DefaultRequestHeaders.Add("User-Agent", "MacroFlowAtlas/1.0");
});

builder.Services.AddHttpClient("RealtimeFeed", client =>
{
    client.Timeout = TimeSpan.FromSeconds(8);
    client.DefaultRequestHeaders.Add("User-Agent", "MacroFlowAtlas/3.0");
});

builder.Services.AddHttpClient("MapTilerTiles", client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.Add("User-Agent", "MacroFlowAtlas/4.0");
});

builder.Services.AddHttpClient("Nominatim", client =>
{
    client.Timeout = TimeSpan.FromSeconds(8);
    client.DefaultRequestHeaders.Add("User-Agent", "MacroFlowAtlas/5.0 (macro-admin-lookup)");
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var extraCorsOrigins = Environment.GetEnvironmentVariable("CORS_ORIGINS")
                       ?? Environment.GetEnvironmentVariable("ALLOWED_ORIGINS");
builder.Services.AddCors(opt =>
{
    opt.AddDefaultPolicy(policy => policy
        .SetIsOriginAllowed(origin => Program.IsAllowedCorsOrigin(origin, extraCorsOrigins))
        .AllowAnyMethod()
        .AllowAnyHeader());
});

var app = builder.Build();

static async Task EnsureSchemaAsync(IServiceProvider services, ILogger logger)
{
    using var scope = services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbUtil.EnsureDatabaseReadyAsync(db);
    logger.LogInformation("Lược đồ cơ sở dữ liệu MacroFlowAtlas đã sẵn sàng.");
}

static async Task SeedDataAsync(IServiceProvider services, DatabaseSeedState seedState, ILogger logger)
{
    using var scope = services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (db.Database.IsNpgsql())
    {
        // Giữ advisory lock trên kết nối riêng trong suốt quá trình seed để tránh đụng độ khi rolling deploy
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await conn.OpenAsync();
        }
        await using var lockCmd = conn.CreateCommand();
        lockCmd.CommandText = "SELECT pg_advisory_lock(8842026);";
        await lockCmd.ExecuteNonQueryAsync();
        try
        {
            await MacroSeeder.SeedAsync(db);
            await GlobalCountriesExpansionSeeder.SeedAsync(db);
            await ProductCatalogSeeder.SeedAsync(db);
            var packDiag = await KnowledgePackLoader.LoadPacksWithDiagnosticsAsync(db, null, logger);
            if (packDiag.FailedFiles.Count > 0)
            {
                logger.LogWarning("Có {Count} gói tri thức JSON nạp lỗi: {Files}", packDiag.FailedFiles.Count, string.Join(", ", packDiag.FailedFiles));
            }
        }
        finally
        {
            await using var unlockCmd = conn.CreateCommand();
            unlockCmd.CommandText = "SELECT pg_advisory_unlock(8842026);";
            await unlockCmd.ExecuteNonQueryAsync();
        }
    }
    else
    {
        await MacroSeeder.SeedAsync(db);
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        await ProductCatalogSeeder.SeedAsync(db);
        var packDiag = await KnowledgePackLoader.LoadPacksWithDiagnosticsAsync(db, null, logger);
        if (packDiag.FailedFiles.Count > 0)
        {
            logger.LogWarning("Có {Count} gói tri thức JSON nạp lỗi: {Files}", packDiag.FailedFiles.Count, string.Join(", ", packDiag.FailedFiles));
        }
    }

    seedState.MarkReady();
    logger.LogInformation("Khởi tạo dữ liệu MacroFlowAtlas hoàn tất.");
}

var seedState = app.Services.GetRequiredService<DatabaseSeedState>();

if (DbUtil.IsPostgres(resolvedConn))
{
    // Trên Render Free + Neon PostgreSQL: mở cổng HTTP ngay lập tức (<1s) để tránh Port-Scan Timeout khi rolling deploy,
    // sau đó chạy DDL + Seed an toàn dưới pg_advisory_lock trên nền.
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        _ = Task.Run(async () =>
        {
            try
            {
                // Hai tiến trình khởi động cùng lúc (rolling deploy) phải lần lượt tạo bảng và nạp dữ liệu
                await using var startupLock = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(resolvedConn, "macroflowatlas");
                await EnsureSchemaAsync(app.Services, app.Logger);
                await SeedDataAsync(app.Services, seedState, app.Logger);
            }
            catch (Exception ex)
            {
                seedState.MarkFailed(ex.Message);
                app.Logger.LogError(ex, "Lỗi khi khởi tạo lược đồ/seed dữ liệu PostgreSQL trên nền.");
            }
        });
    });
}
else
{
    await EnsureSchemaAsync(app.Services, app.Logger);
    await SeedDataAsync(app.Services, seedState, app.Logger);
}

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost
});
// Bản có chốt: nền tảng không nén thêm lần nữa bên trong bộ nhớ đệm đọc ở dưới, nếu không lần đọc sau trả byte đã nén mà thiếu Content-Encoding
app.UseVinaResponseCompression();

// Fast in-memory read cache (90s) for heavy read-only MacroFlow Atlas GET queries (cuts 1.8s DB queries -> ~5ms)
var cacheablePrefixes = new[]
{
    "/api/v1/flows", "/api/v1/transitions", "/api/v1/geo", "/api/v1/products",
    "/api/v1/lifecycle", "/api/v1/analysis", "/api/v1/forecast", "/api/v1/knowledge", "/api/v1/advisor"
};
var mutableCrudPrefixes = new[]
{
    "/api/v1/products", "/api/v1/flows", "/api/v1/knowledge", "/api/v1/forecast"
};
long macroCacheEpoch = 0;

app.Use(async (ctx, next) =>
{
    var path = ctx.Request.Path.Value ?? string.Empty;
    if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && !HttpMethods.IsOptions(ctx.Request.Method)
        && path.StartsWith("/api/v1/", StringComparison.OrdinalIgnoreCase))
    {
        await next();
        if (ctx.Response.StatusCode >= StatusCodes.Status200OK && ctx.Response.StatusCode < StatusCodes.Status400BadRequest)
        {
            Interlocked.Increment(ref macroCacheEpoch);
        }
        return;
    }

    if (HttpMethods.IsGet(ctx.Request.Method)
        && cacheablePrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
    {
        if (!seedState.IsReady)
        {
            ctx.Response.Headers["X-MacroCache"] = "BYPASS-SEEDING";
            ctx.Response.Headers["Cache-Control"] = "no-store";
            await next();
            return;
        }

        var isMutableCrud = mutableCrudPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        var cacheControl = isMutableCrud ? "no-store" : "public, max-age=60";
        var mem = ctx.RequestServices.GetRequiredService<IMemoryCache>();
        var epoch = Interlocked.Read(ref macroCacheEpoch);
        var cacheKey = $"mfa_get:{epoch}:{path}{ctx.Request.QueryString.Value}";
        if (mem.TryGetValue(cacheKey, out (string ContentType, byte[] Body) cached))
        {
            ctx.Response.Headers["X-MacroCache"] = "HIT";
            ctx.Response.Headers["Cache-Control"] = cacheControl;
            ctx.Response.ContentType = cached.ContentType;
            await ctx.Response.Body.WriteAsync(cached.Body, ctx.RequestAborted);
            return;
        }
        var origBody = ctx.Response.Body;
        await using var buf = new MemoryStream();
        ctx.Response.Body = buf;
        await next();
        buf.Position = 0;
        var bytes = buf.ToArray();
        var isOk = ctx.Response.StatusCode == StatusCodes.Status200OK;
        if (isOk && bytes.Length > 0 && bytes.Length < 2_000_000
            && seedState.IsReady && Interlocked.Read(ref macroCacheEpoch) == epoch)
        {
            mem.Set(cacheKey, (ctx.Response.ContentType ?? "application/json; charset=utf-8", bytes), TimeSpan.FromSeconds(90));
        }
        ctx.Response.Body = origBody;
        ctx.Response.Headers["X-MacroCache"] = "MISS";
        ctx.Response.Headers["Cache-Control"] = isOk ? cacheControl : "no-store";
        await origBody.WriteAsync(bytes, ctx.RequestAborted);
        return;
    }
    await next();
});

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.Use(MacroFlowAtlas.Services.CopilotGate.InvokeAsync);
app.Use(async (ctx, next) =>
{
    if (AccessRules.Block(ctx.User, ctx.Request.Method, ctx.Request.Path) is { } status)
    {
        ctx.Response.StatusCode = status;
        await ctx.Response.WriteAsJsonAsync(new { message = status == 401 ? "Cần đăng nhập để xem dữ liệu này." : "Tài khoản của bạn chỉ được xem số liệu công khai." });
        return;
    }
    await next();
});
app.UseAuthorization();

app.MapGet("/api/whoami", (ClaimsPrincipal u) => Results.Ok(new
{
    app = "macroflowatlas",
    sub = u.FindFirst("sub")?.Value,
    name = u.Identity?.Name ?? u.FindFirst("name")?.Value,
    email = u.FindFirst("email")?.Value,
    tenant = u.FindFirst("tenant")?.Value,
    roles = u.FindAll("role").Select(c => c.Value)
})).RequireAuthorization();

app.MapVinaSsoAuthEndpoints(o =>
{
    o.Authority = ssoAuthority;
    o.LegacyPasswordClientSecret = ssoClientSecret;
});

app.MapControllers();
app.UseVinaCorePlatform();
app.MapHub<MacroLiveHub>("/hubs/macro-live");
app.MapGet("/healthz", (DatabaseSeedState state) => Results.Ok(new
{
    status = "healthy",
    service = "MacroFlowAtlas",
    seedReady = state.IsReady,
    seedError = state.LastError,
    timestampUtc = DateTime.UtcNow
})).AllowAnonymous();
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

/// <summary>Điểm khởi chạy ứng dụng MacroFlow Atlas.</summary>
public partial class Program
{
    private static readonly HashSet<string> AllowedCorsHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "macroflowatlas.onrender.com",
        "minisso-pw2f.onrender.com",
        "vinacore-portal.pages.dev"
    };

    /// <summary>Kiểm tra origin hợp lệ cho CORS (allowlist tên miền chính thức, localhost/127.0.0.1 và CORS_ORIGINS).</summary>
    public static bool IsAllowedCorsOrigin(string? origin, string? extraOriginsCsv = null)
    {
        if (string.IsNullOrWhiteSpace(origin)) return false;
        if (!Uri.TryCreate(origin.Trim(), UriKind.Absolute, out var uri)) return false;

        if (!string.IsNullOrWhiteSpace(extraOriginsCsv))
        {
            var normalized = $"{uri.Scheme}://{uri.Authority}".TrimEnd('/');
            foreach (var rawEntry in extraOriginsCsv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var candidate = rawEntry.TrimEnd('/');
                if (string.Equals(candidate, normalized, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(candidate, uri.Host, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        if ((uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
             uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)) &&
            (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
             uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return AllowedCorsHosts.Contains(uri.Host);
    }
}
