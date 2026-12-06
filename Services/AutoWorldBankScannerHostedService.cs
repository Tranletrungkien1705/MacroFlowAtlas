using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Trạng thái runtime dùng chung cho bộ quét dữ liệu tự động World Bank API.
/// </summary>
public sealed class AutoScannerRuntimeState
{
    /// <summary>Khởi tạo trạng thái từ biến môi trường ENABLE_AUTO_SCAN và SCAN_INTERVAL_HOURS.</summary>
    public AutoScannerRuntimeState()
    {
        var enabledEnv = Environment.GetEnvironmentVariable("ENABLE_AUTO_SCAN");
        AutoScanEnabled = !string.Equals(enabledEnv, "false", StringComparison.OrdinalIgnoreCase);

        var intervalRaw = Environment.GetEnvironmentVariable("SCAN_INTERVAL_HOURS");
        IntervalHours = int.TryParse(intervalRaw, out var parsed) && parsed >= 1 ? Math.Min(parsed, 168) : 6;
    }

    /// <summary>Cho biết lịch quét tự động có đang bật hay không.</summary>
    public bool AutoScanEnabled { get; set; }

    /// <summary>Chu kỳ quét tự động tính theo giờ (mặc định 6h).</summary>
    public int IntervalHours { get; set; }

    /// <summary>Thời điểm hoàn thành lượt quét tự động gần nhất (UTC).</summary>
    public DateTime? LastRunAtUtc { get; set; }

    /// <summary>Số bản ghi thêm/cập nhật ở lượt quét gần nhất.</summary>
    public int? LastRecordsUpdated { get; set; }

    /// <summary>Thời điểm dự kiến kích hoạt lượt quét tự động kế tiếp (UTC).</summary>
    public DateTime? NextRunAtUtc { get; set; }
}

/// <summary>
/// Dịch vụ nền (BackgroundService) tự động quét World Bank Open Data API v2 theo chu kỳ 6h/lần
/// mà không chặn quá trình khởi động cổng HTTP của ứng dụng.
/// </summary>
public sealed class AutoWorldBankScannerHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AutoScannerRuntimeState _runtimeState;
    private readonly IHostEnvironment _hostEnv;
    private readonly ILogger<AutoWorldBankScannerHostedService> _logger;

    /// <summary>
    /// Khởi tạo dịch vụ nền quét World Bank API tự động.
    /// </summary>
    public AutoWorldBankScannerHostedService(
        IServiceScopeFactory scopeFactory,
        AutoScannerRuntimeState runtimeState,
        IHostEnvironment hostEnv,
        ILogger<AutoWorldBankScannerHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _runtimeState = runtimeState;
        _hostEnv = hostEnv;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_runtimeState.AutoScanEnabled || _hostEnv.IsEnvironment("Testing"))
        {
            _runtimeState.AutoScanEnabled = false;
            _runtimeState.NextRunAtUtc = null;
            _logger.LogInformation("AutoWorldBankScannerHostedService đã tắt theo cấu hình môi trường.");
            return;
        }

        // Chờ 20 giây sau khi app khởi chạy để cổng HTTP/health check lên tức thì trên Render
        _runtimeState.NextRunAtUtc = DateTime.UtcNow.AddSeconds(20);
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        bool initialAttemptRetried = false;
        while (!stoppingToken.IsCancellationRequested)
        {
            bool succeeded = false;
            try
            {
                await WaitForDatabaseSeededAsync(stoppingToken);

                using var scope = _scopeFactory.CreateScope();
                var scanner = scope.ServiceProvider.GetRequiredService<IWorldKnowledgeScannerService>();
                var triggerLabel = $"Auto-Scheduled ({_runtimeState.IntervalHours}h)";

                var log = await scanner.SyncWorldBankAsync(new ScannerSyncRequest
                {
                    RecomputeForecastAfterSync = true,
                    Trigger = triggerLabel
                }, stoppingToken);

                _runtimeState.LastRunAtUtc = log.FinishedAtUtc;
                _runtimeState.LastRecordsUpdated = log.RecordsInserted + log.RecordsUpdated;
                _runtimeState.NextRunAtUtc = DateTime.UtcNow.AddHours(_runtimeState.IntervalHours);
                succeeded = true;

                _logger.LogInformation(
                    "AutoWorldBankScanner hoàn tất [{Trigger}]: Status={Status}, Inserted={Inserted}, Updated={Updated}",
                    triggerLabel, log.Status, log.RecordsInserted, log.RecordsUpdated);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AutoWorldBankScanner gặp lỗi tạm thời.");
                if (!initialAttemptRetried)
                {
                    initialAttemptRetried = true;
                    _runtimeState.NextRunAtUtc = DateTime.UtcNow.AddSeconds(15);
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    continue;
                }
                _runtimeState.NextRunAtUtc = DateTime.UtcNow.AddHours(_runtimeState.IntervalHours);
            }

            try
            {
                if (succeeded) initialAttemptRetried = true;
                await Task.Delay(TimeSpan.FromHours(_runtimeState.IntervalHours), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task WaitForDatabaseSeededAsync(CancellationToken ct)
    {
        for (int attempt = 0; attempt < 45 && !ct.IsCancellationRequested; attempt++)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                if (await db.ScanJobLogs.AnyAsync(ct))
                {
                    await Task.Delay(TimeSpan.FromSeconds(3), ct);
                    return;
                }
            }
            catch
            {
                // DB đang khởi tạo bất đồng bộ trên PostgreSQL
            }

            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
    }
}
