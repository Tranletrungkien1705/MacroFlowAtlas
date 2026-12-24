using MacroFlowAtlas.Data;
using MacroFlowAtlas.Hubs;
using MacroFlowAtlas.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

public sealed record AlertEvaluationRunResult(
    DateTime ExecutedAtUtc,
    int EvaluatedRulesCount,
    int TriggeredAlertsCount,
    int DispatchedDigestsCount);

/// <summary>
/// Worker chạy nền định kỳ đánh giá ngưỡng cảnh báo Watchlist &amp; phát bản tin Pulse đến hạn.
/// </summary>
public sealed class AlertEvaluationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AlertEvaluationWorker> _logger;
    private readonly IHubContext<MacroLiveHub>? _hubContext;

    public AlertEvaluationWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<AlertEvaluationWorker> logger,
        IHubContext<MacroLiveHub>? hubContext = null)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _hubContext = hubContext;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(25), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                AlertEvaluationRunResult? summary = null;
                var since = DateTime.UtcNow.AddMinutes(-4);
                await SingleRunner.TryRunAsync(_scopeFactory, 8842027,
                    db => db.MacroTriggeredAlerts.AnyAsync(a => a.TriggeredAtUtc > since, stoppingToken),
                    async () => summary = await RunEvaluationCycleAsync(stoppingToken), stoppingToken);
                if (summary == null)
                {
                    _logger.LogInformation("AlertEvaluationWorker: tiến trình khác vừa đánh giá, bỏ qua lượt này.");
                }
                else if (summary.TriggeredAlertsCount > 0 || summary.DispatchedDigestsCount > 0)
                {
                    _logger.LogInformation(
                        "AlertEvaluationWorker: Đã đánh giá {Rules} quy tắc ({Triggered} kích hoạt) và phát {Digests} bản tin Pulse.",
                        summary.EvaluatedRulesCount,
                        summary.TriggeredAlertsCount,
                        summary.DispatchedDigestsCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AlertEvaluationWorker gặp lỗi trong chu kỳ đánh giá tự động.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Thực thi một chu kỳ đánh giá toàn bộ quy tắc đang bật và phát các bản tin Pulse đã tới hạn.
    /// </summary>
    public async Task<AlertEvaluationRunResult> RunEvaluationCycleAsync(CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var watchlist = scope.ServiceProvider.GetRequiredService<MacroWatchlistService>();
        var bi = scope.ServiceProvider.GetRequiredService<BiIntelligenceService>();

        var evalResult = await watchlist.EvaluateAllRulesAsync(ct);

        var now = DateTime.UtcNow;
        var dueSubs = await db.ReportPulseSubscriptions
            .AsNoTracking()
            .Where(s => s.IsEnabled && s.NextRunAtUtc <= now)
            .Select(s => s.Id)
            .ToListAsync(ct);

        int dispatched = 0;
        foreach (var subId in dueSubs)
        {
            var res = await bi.DispatchPulseDigestAsync(subId, isTest: false, ct);
            if (res != null) dispatched++;
        }

        if (_hubContext != null && (evalResult.TriggeredCount > 0 || dispatched > 0))
        {
            await _hubContext.Clients.All.SendAsync("ReceivePulseAlertBatch", new
            {
                executedAtUtc = now,
                triggeredCount = evalResult.TriggeredCount,
                dispatchedDigests = dispatched
            }, ct);
        }

        return new AlertEvaluationRunResult(
            ExecutedAtUtc: now,
            EvaluatedRulesCount: evalResult.Evaluations.Count,
            TriggeredAlertsCount: evalResult.TriggeredCount,
            DispatchedDigestsCount: dispatched);
    }
}
