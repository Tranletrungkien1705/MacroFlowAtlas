using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API dự báo 10 năm tương lai (2027-2036) theo 3 kịch bản P10/P50/P90
/// và động cơ Địa chính trị, Nguyên thủ Quốc gia, Đối thủ &amp; Bù đắp Điểm yếu 14 nền kinh tế lớn.
/// </summary>
[ApiController]
[Route("api/v1/forecast")]
public class ForecastController : ControllerBase
{
    private readonly IForecastEngineService _forecastEngine;
    private readonly GeopoliticalForecastEngine _geoEngine;

    /// <summary>
    /// Khởi tạo ForecastController.
    /// </summary>
    public ForecastController(IForecastEngineService forecastEngine, GeopoliticalForecastEngine? geoEngine = null)
    {
        _forecastEngine = forecastEngine;
        _geoEngine = geoEngine ?? new GeopoliticalForecastEngine();
    }

    /// <summary>
    /// Lấy phân tích Địa chính trị, Nguyên thủ, Đối thủ, Điểm yếu 2026 → Bù đắp 2036 &amp; Niềm tin Tương lai của 14 nền kinh tế lớn.
    /// </summary>
    [HttpGet("geopolitics")]
    public ActionResult<GeopoliticalOverviewResponseDto> GetGeopoliticsOverview([FromQuery] int year = 2036)
    {
        var overview = _geoEngine.GetOverview(year);
        return Ok(overview);
    }

    /// <summary>
    /// So sánh đối đầu trực diện giữa 2 nền kinh tế (nguyên thủ, thuế quan, niềm tin tương lai, chuyển dịch chuỗi cung ứng &amp; lan tỏa tới VN).
    /// </summary>
    [HttpGet("geopolitics/compare")]
    public ActionResult<GeopoliticalComparisonDto> CompareGeopolitics(
        [FromQuery] string a = "US",
        [FromQuery] string b = "CN",
        [FromQuery] int year = 2036)
    {
        var comparison = _geoEngine.CompareCountries(a, b, year);
        return Ok(comparison);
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
    [Authorize]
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
