using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API Đường cong Lợi suất Trái phiếu &amp; Chính sách Lãi suất NHTW Đa khu vực (Fed, ECB, PBOC, BOJ, SBV, BOE, RBI, ASEAN).
/// </summary>
[ApiController]
[Route("api/v1/monetary")]
public sealed class MonetaryPolicyController(MonetaryYieldService service) : ControllerBase
{
    [HttpGet("yield-curves")]
    public async Task<IActionResult> GetYieldCurves(
        [FromQuery] string? q = null,
        [FromQuery] string? stance = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var res = await service.GetYieldCurvesAsync(q, stance, page, pageSize, ct);
        return Ok(res);
    }

    [Authorize]
    [HttpPost("simulate-shift")]
    public async Task<IActionResult> SimulateShift([FromBody] YieldShiftSimulationRequest request, CancellationToken ct = default)
    {
        var res = await service.SimulateYieldShiftAsync(request ?? new YieldShiftSimulationRequest(), ct);
        return Ok(res);
    }

    [HttpGet("export.xlsx")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> ExportExcel(CancellationToken ct = default)
    {
        var bytes = await service.ExportYieldCurvesExcelAsync(ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"macro-yield-curves-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    [HttpGet("export.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> ExportPdf(CancellationToken ct = default)
    {
        var bytes = await service.ExportYieldCurvesPdfAsync(ct);
        return File(bytes, "application/pdf",
            $"macro-yield-curves-{DateTime.UtcNow:yyyyMMdd}.pdf");
    }
}
