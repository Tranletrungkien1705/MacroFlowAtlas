using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API quét tri thức kinh tế mở từ World Bank API v2, nạp JSON tùy chỉnh và xem nhật ký quét.
/// </summary>
[ApiController]
[Route("api/v1/scanner")]
public class ScannerController : ControllerBase
{
    private readonly IWorldKnowledgeScannerService _scanner;

    /// <summary>
    /// Khởi tạo ScannerController.
    /// </summary>
    public ScannerController(IWorldKnowledgeScannerService scanner)
    {
        _scanner = scanner;
    }

    /// <summary>
    /// Kích hoạt đồng bộ dữ liệu thực tế từ World Bank Open Data API v2 (kèm fallback an toàn).
    /// </summary>
    [Authorize]
    [HttpPost("sync")]
    public async Task<IActionResult> SyncWorldBank(
        [FromBody] ScannerSyncRequest? request,
        CancellationToken ct = default)
    {
        try
        {
            var log = await _scanner.SyncWorldBankAsync(request ?? new ScannerSyncRequest(), ct);
            return Ok(log);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Nạp trực tiếp dữ liệu chỉ số tri thức vĩ mô dạng JSON tùy chỉnh.
    /// </summary>
    [Authorize]
    [HttpPost("ingest")]
    public async Task<IActionResult> IngestCustom(
        [FromBody] CustomKnowledgeIngestRequest request,
        CancellationToken ct = default)
    {
        if (request == null || request.Metrics.Count == 0)
        {
            return BadRequest(new { message = "Danh sách chỉ số nạp vào không được rỗng." });
        }
        var log = await _scanner.IngestCustomKnowledgeAsync(request, ct);
        return Ok(log);
    }

    /// <summary>
    /// Truy vấn nhật ký các phiên quét tri thức gần nhất.
    /// </summary>
    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs([FromQuery] int take = 25, CancellationToken ct = default)
    {
        var logs = await _scanner.GetLogsAsync(take, ct);
        return Ok(logs);
    }

    /// <summary>
    /// Trả về trạng thái cấu hình và lịch chạy của bộ quét World Bank Open Data API tự động.
    /// </summary>
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken ct = default)
    {
        var status = await _scanner.GetStatusAsync(ct);
        return Ok(status);
    }
}
