using MacroFlowAtlas.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API cố vấn đầu tư và phân tích hiệu ứng lấn át chính sách giữa 28+ phân ngành cụ thể.
/// </summary>
[ApiController]
[Route("api/v1/advisor")]
public class AdvisorController : ControllerBase
{
    private readonly IInvestmentAdvisorService _advisor;

    /// <summary>Khởi tạo AdvisorController.</summary>
    public AdvisorController(IInvestmentAdvisorService advisor)
    {
        _advisor = advisor;
    }

    /// <summary>
    /// Đánh giá xếp hạng NÊN ĐẦU TƯ / THEO DÕI / TRÁNH (LẤN ÁT) cho toàn bộ phân ngành tại địa bàn và năm.
    /// </summary>
    [HttpGet("investment")]
    public async Task<IActionResult> EvaluateInvestment(
        [FromQuery] string geoCode = "VN",
        [FromQuery] int year = 2026,
        [FromQuery] string scenario = "baseline",
        CancellationToken ct = default)
    {
        var result = await _advisor.EvaluateInvestmentAsync(geoCode, year, scenario, ct);
        return Ok(result);
    }
}
