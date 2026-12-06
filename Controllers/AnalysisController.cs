using MacroFlowAtlas.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API phân tích tác động đa ngành lên sức khỏe và tăng trưởng Ngành Dịch vụ.
/// </summary>
[ApiController]
[Route("api/v1/analysis")]
public class AnalysisController : ControllerBase
{
    private readonly IServiceImpactAnalyzer _analyzer;

    /// <summary>
    /// Khởi tạo AnalysisController.
    /// </summary>
    public AnalysisController(IServiceImpactAnalyzer analyzer)
    {
        _analyzer = analyzer;
    }

    /// <summary>
    /// Phân tích toàn bộ 7 ngành phi dịch vụ để lượng hóa sức khỏe và bài phân tích Ngành Dịch vụ.
    /// </summary>
    [HttpGet("services/{geoCode}")]
    public async Task<IActionResult> AnalyzeServices(
        string geoCode,
        [FromQuery] int year = 2026,
        CancellationToken ct = default)
    {
        var result = await _analyzer.AnalyzeAsync(geoCode, year, ct);
        return Ok(result);
    }
}
