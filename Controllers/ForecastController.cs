using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API dự báo 10 năm tương lai (2027-2036) theo 3 kịch bản với dải tin cậy P10/P50/P90.
/// </summary>
[ApiController]
[Route("api/v1/forecast")]
public class ForecastController : ControllerBase
{
    private readonly IForecastEngineService _forecastEngine;

    /// <summary>
    /// Khởi tạo ForecastController.
    /// </summary>
    public ForecastController(IForecastEngineService forecastEngine)
    {
        _forecastEngine = forecastEngine;
    }

    /// <summary>
    /// Lấy chuỗi lịch sử và dự báo 10 năm (2027-2036) cho một địa bàn, ngành và kịch bản.
    /// </summary>
    [HttpGet("{geoCode}")]
    public async Task<IActionResult> GetForecast(
        string geoCode,
        [FromQuery] string sector = "SERVICES",
        [FromQuery] string scenario = "baseline",
        CancellationToken ct = default)
    {
        var result = await _forecastEngine.GetForecastSeriesAsync(geoCode, sector, scenario, ct);
        return Ok(result);
    }

    /// <summary>
    /// Tính toán lại toàn bộ dự báo 2027-2036 và lưu xuống cơ sở dữ liệu.
    /// </summary>
    [HttpPost("recompute")]
    public async Task<IActionResult> Recompute(
        [FromBody] RecomputeForecastRequest? request,
        CancellationToken ct = default)
    {
        var req = request ?? new RecomputeForecastRequest();
        var updatedCount = await _forecastEngine.RecomputeAndPersistAsync(req.GeoCode, req.Scenario, ct);
        return Ok(new { updatedRecords = updatedCount, scenario = req.Scenario });
    }
}
