using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API Quản lý Quy tắc Watchlist Tỷ giá (USD/VND, CNY/VND), Hàng hóa &amp; Cước Vận tải + Đánh giá ngưỡng trực tiếp.
/// </summary>
[ApiController]
[Route("api/v1/watchlist")]
public class WatchlistController : ControllerBase
{
    private readonly MacroWatchlistService _watchlist;

    public WatchlistController(MacroWatchlistService watchlist)
    {
        _watchlist = watchlist;
    }

    [HttpGet("telemetry")]
    public async Task<IActionResult> GetTelemetry(CancellationToken ct = default)
    {
        var metrics = await _watchlist.BuildLiveTelemetryAsync(ct);
        return Ok(metrics);
    }

    [HttpGet("rules")]
    public async Task<IActionResult> GetRules(
        [FromQuery] string? q = null,
        [FromQuery] string? category = null,
        [FromQuery] bool? enabled = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var paged = await _watchlist.GetRulesPagedAsync(q, category, enabled, page, pageSize, ct);
        return Ok(paged);
    }

    [Authorize]
    [HttpPost("rules")]
    public async Task<IActionResult> CreateRule([FromBody] UpsertWatchAlertRuleRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var created = await _watchlist.CreateRuleAsync(request, ct);
            return Ok(created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPut("rules/{id:int}")]
    public async Task<IActionResult> UpdateRule(int id, [FromBody] UpsertWatchAlertRuleRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var updated = await _watchlist.UpdateRuleAsync(id, request, ct);
        if (updated == null) return NotFound(new { message = $"Không tìm thấy quy tắc #{id}." });
        return Ok(updated);
    }

    [Authorize]
    [HttpPost("rules/{id:int}/toggle")]
    public async Task<IActionResult> ToggleRule(int id, CancellationToken ct = default)
    {
        var updated = await _watchlist.ToggleRuleAsync(id, ct);
        if (updated == null) return NotFound(new { message = $"Không tìm thấy quy tắc #{id}." });
        return Ok(updated);
    }

    [Authorize]
    [HttpDelete("rules/{id:int}")]
    public async Task<IActionResult> DeleteRule(int id, CancellationToken ct = default)
    {
        var deleted = await _watchlist.DeleteRuleAsync(id, ct);
        if (!deleted) return NotFound(new { message = $"Không tìm thấy quy tắc #{id}." });
        return NoContent();
    }

    [Authorize]
    [HttpPost("evaluate")]
    public async Task<IActionResult> EvaluateAll(CancellationToken ct = default)
    {
        var report = await _watchlist.EvaluateAllRulesAsync(ct);
        return Ok(report);
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> GetAlerts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var paged = await _watchlist.GetTriggeredAlertsPagedAsync(page, pageSize, ct);
        return Ok(paged);
    }

    [Authorize]
    [HttpPost("alerts/{id:int}/ack")]
    public async Task<IActionResult> AcknowledgeAlert(int id, CancellationToken ct = default)
    {
        var updated = await _watchlist.AcknowledgeAlertAsync(id, ct);
        if (updated == null) return NotFound(new { message = $"Không tìm thấy cảnh báo #{id}." });
        return Ok(updated);
    }

    [Authorize]
    [HttpPost("rules/bulk-toggle")]
    public async Task<IActionResult> BulkToggleRules([FromBody] BulkWatchToggleRequest request, CancellationToken ct = default)
    {
        var result = await _watchlist.BulkToggleRulesAsync(request?.Ids ?? new List<int>(), request?.Enabled ?? true, ct);
        return Ok(result);
    }

    [Authorize]
    [HttpPost("alerts/bulk-ack")]
    public async Task<IActionResult> BulkAcknowledgeAlerts([FromBody] BulkWatchIdsRequest request, CancellationToken ct = default)
    {
        var result = await _watchlist.BulkAcknowledgeAlertsAsync(request?.Ids ?? new List<int>(), ct);
        return Ok(result);
    }

    [Authorize]
    [HttpPost("bulk-action")]
    public async Task<IActionResult> BulkAction([FromBody] BatchActionRequest request, CancellationToken ct = default)
    {
        if (request == null)
        {
            return BadRequest(new { message = "Yêu cầu thao tác hàng loạt không hợp lệ." });
        }
        try
        {
            var result = await _watchlist.ExecuteBulkActionAsync(request, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("pulses/digest")]
    public async Task<IActionResult> GetPulseDigest(CancellationToken ct = default)
    {
        var digest = await _watchlist.BuildPulseDigestAsync(ct);
        return Ok(digest);
    }
}
