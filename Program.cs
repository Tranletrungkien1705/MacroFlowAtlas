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

// Đăng ký toàn bộ dịch vụ theo chuẩn SOLID (Dependency Inversion)
builder.Services.AddScoped<IGeoHierarchyService, GeoHierarchyService>();
builder.Services.AddScoped<IMacroFlowService, MacroFlowService>();
builder.Services.AddScoped<IServiceImpactAnalyzer, ServiceImpactAnalyzer>();
builder.Services.AddScoped<IForecastEngineService, ForecastEngineService>();
builder.Services.AddScoped<IWorldKnowledgeScannerService, WorldKnowledgeScannerService>();
builder.Services.AddScoped<IInvestmentAdvisorService, InvestmentAdvisorService>();
builder.Services.AddScoped<IIndustryTransitionService, IndustryTransitionService>();
builder.Services.AddScoped<IKnowledgeComprehensionService, KnowledgeComprehensionService>();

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

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbUtil.EnsureDatabaseReadyAsync(db);
    await MacroSeeder.SeedAsync(db);
    await KnowledgePackLoader.LoadPacksAsync(db);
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
