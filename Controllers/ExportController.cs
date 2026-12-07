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
}
