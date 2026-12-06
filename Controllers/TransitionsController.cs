using MacroFlowAtlas.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API truy vấn quy luật bảo toàn và chuyển đổi thay thế ngành theo đa khu vực và khoảng thời gian.
/// </summary>
[ApiController]
[Route("api/v1/transitions")]
public class TransitionsController : ControllerBase
{
    private readonly IIndustryTransitionService _transitionService;

    /// <summary>Khởi tạo TransitionsController.</summary>
    public TransitionsController(IIndustryTransitionService transitionService)
    {
        _transitionService = transitionService;
    }

    /// <summary>
    /// Lấy danh sách chuyển đổi ngành (cũ -> mới thay thế) lọc theo nhiều mã địa bàn (geoCodes) và khoảng năm (fromYear..toYear).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetTransitions(
        [FromQuery] string? geoCodes = null,
        [FromQuery] int? fromYear = null,
        [FromQuery] int? toYear = null,
        CancellationToken ct = default)
    {
        var codes = string.IsNullOrWhiteSpace(geoCodes)
            ? null
            : geoCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var result = await _transitionService.GetTransitionsAsync(codes, fromYear, toYear, ct);
        return Ok(result);
    }
}
