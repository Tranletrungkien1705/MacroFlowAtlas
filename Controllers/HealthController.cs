using MacroFlowAtlas.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API kiểm tra tình trạng sống và thống kê dữ liệu phục vụ Render Health Check.
/// </summary>
[ApiController]
[Route("api/v1/health")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<HealthController> _logger;
    private readonly DatabaseSeedState? _seedState;

    /// <summary>
    /// Khởi tạo HealthController.
    /// </summary>
    public HealthController(AppDbContext db, ILogger<HealthController> logger, DatabaseSeedState? seedState = null)
    {
        _db = db;
        _logger = logger;
        _seedState = seedState;
    }

    /// <summary>
    /// Trả về trạng thái hệ thống, loại DB đang chạy và tổng số bản ghi địa lý/luồng/chỉ số/sản phẩm.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetHealth(CancellationToken ct)
    {
        var provider = _db.Database.IsNpgsql() ? "PostgreSQL (Neon)" : "SQLite";
        try
        {
            var geoCount = await _db.GeoNodes.CountAsync(ct);
            var countryCount = await _db.GeoNodes.CountAsync(x => x.Level == 1, ct);
            var wardCount = await _db.GeoNodes.CountAsync(x => x.Level == 4, ct);
            var flowCount = await _db.SectorFlowEdges.CountAsync(ct);
            var metricCount = await _db.SectorAnnualMetrics.CountAsync(ct);
            var productCount = await _db.EconomicProducts.CountAsync(ct);

            var seedReady = _seedState?.IsReady ?? (geoCount > 0 && productCount > 0);
            var isHealthy = seedReady && geoCount > 0;

            return Ok(new
            {
                status = isHealthy ? "healthy" : "initializing",
                seedReady,
                provider,
                geoNodes = geoCount,
                countries = countryCount,
                vietnamWards = wardCount,
                flowEdges = flowCount,
                annualMetrics = metricCount,
                economicProducts = productCount,
                utc = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Health check chạy trong lúc DB đang khởi tạo schema.");
            // Trong những giây đầu khởi tạo schema bất đồng bộ trên PostgreSQL vẫn trả 200 cho Render health check
            return Ok(new
            {
                status = "initializing",
                seedReady = false,
                provider,
                geoNodes = 0,
                countries = 0,
                vietnamWards = 0,
                flowEdges = 0,
                annualMetrics = 0,
                economicProducts = 0,
                utc = DateTime.UtcNow
            });
        }
    }
}
