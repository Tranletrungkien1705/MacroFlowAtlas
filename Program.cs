using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Services;

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.AddSingleton<AutoScannerRuntimeState>();

if (!builder.Environment.IsEnvironment("Testing") &&
    !string.Equals(Environment.GetEnvironmentVariable("ENABLE_AUTO_SCAN"), "false", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHostedService<AutoWorldBankScannerHostedService>();
}

builder.Services.AddHttpClient("WorldBank", client =>
{
    client.BaseAddress = new Uri("https://api.worldbank.org/");
    client.DefaultRequestHeaders.Add("User-Agent", "MacroFlowAtlas/1.0");
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(opt =>
{
    opt.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

static async Task InitializeDatabaseAsync(IServiceProvider services, ILogger logger)
{
    using var scope = services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbUtil.EnsureDatabaseReadyAsync(db);
    await MacroSeeder.SeedAsync(db);
    await ProductCatalogSeeder.SeedAsync(db);
    await KnowledgePackLoader.LoadPacksAsync(db);
    logger.LogInformation("Khởi tạo dữ liệu MacroFlowAtlas hoàn tất.");
}

if (DbUtil.IsPostgres(resolvedConn))
{
    // Trên Render Free + Neon PostgreSQL: chạy seed bất đồng bộ sau khi mở cổng HTTP để tránh timeout port-scan
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await InitializeDatabaseAsync(app.Services, app.Logger);
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "Lỗi khi seed dữ liệu PostgreSQL trên nền.");
            }
        });
    });
}
else
{
    await InitializeDatabaseAsync(app.Services, app.Logger);
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();

/// <summary>Điểm khởi chạy ứng dụng MacroFlow Atlas.</summary>
public partial class Program { }
