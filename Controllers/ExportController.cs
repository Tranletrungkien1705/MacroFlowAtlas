using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// Xuất báo cáo Bản đồ Dòng vốn Vĩ mô 2026–2036 ra Excel (.xlsx) và PDF (.pdf).
/// </summary>
[ApiController]
[Route("api/v1/export")]
public class ExportController(IMacroExportService exportService) : ControllerBase
{
    /// <summary>Xuất file Excel đa sheet (9 ngành, 45 tiểu ngành, dự báo 2026–2036, dòng vốn, 46 quốc gia/khu vực).</summary>
    [HttpGet("macro.xlsx")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> ExportExcel(CancellationToken ct)
    {
        var bytes = await exportService.ExportExcelAsync(ct);
        var fileName = $"macroflow-atlas-2026-2036-{DateTime.UtcNow:yyyyMMdd}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    /// <summary>Xuất báo cáo PDF Bản đồ Dòng vốn Vĩ mô 10 năm 2026–2036 &amp; Top Ngành tăng trưởng.</summary>
    [HttpGet("macro.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> ExportPdf(CancellationToken ct)
    {
        var bytes = await exportService.ExportPdfAsync(ct);
        var fileName = $"macroflow-atlas-report-{DateTime.UtcNow:yyyyMMdd}.pdf";
        return File(bytes, "application/pdf", fileName);
    }

    /// <summary>Xuất Executive Macro Brief PDF kèm kịch bản Mô phỏng Sốc Tỷ giá / Cước / Thuế &amp; Watchlist.</summary>
    [HttpGet("executive-brief.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> ExportExecutiveBriefPdf(
        [FromQuery] string geoCode = "VN",
        [FromQuery] int year = 2026,
        [FromQuery] double usdVndPct = 5.0,
        [FromQuery] double cnyVndPct = 3.0,
        [FromQuery] double freightPct = 30.0,
        [FromQuery] double tariffPct = 15.0,
        [FromQuery] double oilPct = 8.0,
        [FromQuery] double rateBps = 50.0,
        CancellationToken ct = default)
    {
        var req = new MacroShockRequest
        {
            GeoCode = geoCode,
            Year = year,
            UsdVndChangePct = usdVndPct,
            CnyVndChangePct = cnyVndPct,
            FreightSpikePct = freightPct,
            TariffShockPct = tariffPct,
            OilPriceChangePct = oilPct,
            InterestRateBps = rateBps
        };
        var bytes = await exportService.ExportExecutiveBriefPdfAsync(req, ct);
        return File(bytes, "application/pdf", $"executive-macro-brief-{geoCode.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMdd}.pdf");
    }

    /// <summary>Xuất Multi-Sheet Excel (8 sheet gồm Lãi suất &amp; Lợi suất NHTW) theo bộ tham số Sốc Vĩ mô tùy chỉnh.</summary>
    [HttpGet("scenario-brief.xlsx")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> ExportScenarioExcel(
        [FromQuery] string geoCode = "VN",
        [FromQuery] int year = 2026,
        [FromQuery] double usdVndPct = 5.0,
        [FromQuery] double cnyVndPct = 3.0,
        [FromQuery] double freightPct = 30.0,
        [FromQuery] double tariffPct = 15.0,
        [FromQuery] double oilPct = 8.0,
        [FromQuery] double rateBps = 50.0,
        CancellationToken ct = default)
    {
        var req = new MacroShockRequest
        {
            GeoCode = geoCode,
            Year = year,
            UsdVndChangePct = usdVndPct,
            CnyVndChangePct = cnyVndPct,
            FreightSpikePct = freightPct,
            TariffShockPct = tariffPct,
            OilPriceChangePct = oilPct,
            InterestRateBps = rateBps
        };
        var bytes = await exportService.ExportScenarioExcelAsync(req, ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"macro-scenario-brief-{geoCode.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }
}
