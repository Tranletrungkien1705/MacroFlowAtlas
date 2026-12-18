using System.Security.Claims;
using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API Điều hành BI: Pulse Subscriptions, Threshold Alert Rules, Cross-Filter Drilldown &amp; Expiring Snapshots.
/// </summary>
[ApiController]
[Route("api/v1/bi")]
public class BiController : ControllerBase
{
    private readonly BiIntelligenceService _bi;
    private readonly AlertEvaluationWorker? _worker;

    public BiController(BiIntelligenceService bi, AlertEvaluationWorker? worker = null)
    {
        _bi = bi;
        _worker = worker;
    }

    [HttpGet("pulses")]
    public async Task<IActionResult> GetPulses(CancellationToken ct = default)
    {
        var overview = await _bi.GetPulsesOverviewAsync(ct);
        return Ok(overview);
    }

    [Authorize]
    [HttpPost("pulses")]
    public async Task<IActionResult> CreatePulse([FromBody] UpsertPulseSubscriptionRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var created = await _bi.CreatePulseAsync(request, ct);
            return Ok(created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPut("pulses/{id:int}")]
    public async Task<IActionResult> UpdatePulse(int id, [FromBody] UpsertPulseSubscriptionRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var updated = await _bi.UpdatePulseAsync(id, request, ct);
        if (updated == null) return NotFound(new { message = $"Không tìm thấy đăng ký Pulse #{id}." });
        return Ok(updated);
    }

    [Authorize]
    [HttpDelete("pulses/{id:int}")]
    public async Task<IActionResult> DeletePulse(int id, CancellationToken ct = default)
    {
        var deleted = await _bi.DeletePulseAsync(id, ct);
        if (!deleted) return NotFound(new { message = $"Không tìm thấy đăng ký Pulse #{id}." });
        return NoContent();
    }

    [Authorize]
    [HttpPost("pulses/{id:int}/send-test")]
    public async Task<IActionResult> SendTestPulse(int id, CancellationToken ct = default)
    {
        var res = await _bi.DispatchPulseDigestAsync(id, isTest: true, ct);
        if (res == null) return NotFound(new { message = $"Không tìm thấy đăng ký Pulse #{id}." });
        return Ok(res);
    }

    [HttpGet("digests")]
    public async Task<IActionResult> GetDigests([FromQuery] int take = 30, CancellationToken ct = default)
    {
        var digests = await _bi.GetRecentDigestsAsync(take, ct);
        return Ok(new { items = digests, count = digests.Count });
    }

    [HttpGet("alert-rules")]
    public async Task<IActionResult> GetAlertRules(
        [FromQuery] string? q = null,
        [FromQuery] string? category = null,
        [FromQuery] bool? enabled = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var paged = await _bi.GetThresholdAlertRulesAsync(q, category, enabled, page, pageSize, ct);
        return Ok(paged);
    }

    [Authorize]
    [HttpPost("alert-rules")]
    public async Task<IActionResult> CreateAlertRule([FromBody] UpsertThresholdAlertRuleRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var created = await _bi.CreateThresholdAlertRuleAsync(request, ct);
            return Ok(created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPut("alert-rules/{id:int}")]
    public async Task<IActionResult> UpdateAlertRule(int id, [FromBody] UpsertThresholdAlertRuleRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var updated = await _bi.UpdateThresholdAlertRuleAsync(id, request, ct);
        if (updated == null) return NotFound(new { message = $"Không tìm thấy quy tắc cảnh báo #{id}." });
        return Ok(updated);
    }

    [Authorize]
    [HttpPost("alert-rules/evaluate")]
    public async Task<IActionResult> EvaluateAlertRules(CancellationToken ct = default)
    {
        if (_worker != null)
        {
            var run = await _worker.RunEvaluationCycleAsync(ct);
            return Ok(run);
        }
        return Ok(new AlertEvaluationRunResult(DateTime.UtcNow, 0, 0, 0));
    }

    [HttpGet("alert-history")]
    public async Task<IActionResult> GetAlertHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var history = await _bi.GetAlertHistoryAsync(page, pageSize, ct);
        return Ok(history);
    }

    [HttpGet("drilldown")]
    public async Task<IActionResult> GetDrilldown(
        [FromQuery] string metric = "flow_volume",
        [FromQuery] string dimension = "sector",
        [FromQuery] string value = "",
        [FromQuery] int year = 2026,
        [FromQuery] string? geoCode = null,
        [FromQuery] string? scenario = "baseline",
        CancellationToken ct = default)
    {
        var res = await _bi.ExecuteDrilldownAsync(new DrilldownQuery
        {
            Metric = metric,
            Dimension = dimension,
            Value = value,
            Year = year,
            GeoCode = geoCode,
            Scenario = scenario
        }, ct);
        return Ok(res);
    }

    [Authorize]
    [HttpPost("snapshots")]
    public async Task<IActionResult> CreateSnapshot([FromBody] CreateSnapshotShareRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var actor = User.FindFirst("email")?.Value
            ?? User.FindFirst("sub")?.Value
            ?? User.Identity?.Name
            ?? "operator";
        var origin = Request.Headers.Origin.FirstOrDefault()
            ?? $"{Request.Scheme}://{Request.Host}";
        var created = await _bi.CreateSnapshotAsync(request, actor, origin, ct);
        return Ok(created);
    }

    [AllowAnonymous]
    [HttpGet("snapshots/{token}")]
    public async Task<IActionResult> GetSnapshotByToken(string token, CancellationToken ct = default)
    {
        var (status, data, message) = await _bi.GetSnapshotByTokenAsync(token, ct);
        return status switch
        {
            SnapshotLookupStatus.Valid when data != null => Ok(data),
            SnapshotLookupStatus.Expired => StatusCode(StatusCodes.Status410Gone, new { error = "SNAPSHOT_EXPIRED", message }),
            SnapshotLookupStatus.NotFound => NotFound(new { error = "SNAPSHOT_NOT_FOUND", message }),
            _ => Unauthorized(new { error = "INVALID_SNAPSHOT_TOKEN", message })
        };
    }
}
