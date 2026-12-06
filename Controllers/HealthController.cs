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

    /// <summary>
    /// Khởi tạo HealthController.
    /// </summary>
    public HealthController(AppDbContext db, ILogger<HealthController> logger)
    {
        _db = db;
        _logger = logger;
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
            var wardCount = await _db.GeoNodes.CountAsync(x => x.Level == 4, ct);
            var flowCount = await _db.SectorFlowEdges.CountAsync(ct);
            var metricCount = await _db.SectorAnnualMetrics.CountAsync(ct);
            var productCount = await _db.EconomicProducts.CountAsync(ct);

            return Ok(new
            {
                status = geoCount > 0 ? "healthy" : "initializing",
                provider,
                geoNodes = geoCount,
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
                provider,
                geoNodes = 0,
                vietnamWards = 0,
                flowEdges = 0,
                annualMetrics = 0,
                economicProducts = 0,
                utc = DateTime.UtcNow
            });
        }
    }
}
