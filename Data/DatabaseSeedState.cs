namespace MacroFlowAtlas.Data;

/// <summary>
/// Trạng thái sẵn sàng của quá trình khởi tạo và seed dữ liệu nền (Neon PostgreSQL / SQLite).
/// Giúp AutoWorldBankScannerHostedService và HealthController đồng bộ chính xác sau khi toàn bộ seed hoàn tất.
/// </summary>
public sealed class DatabaseSeedState
{
    private readonly ManualResetEventSlim _readyEvent = new(false);
    private readonly TaskCompletionSource<bool> _readyTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool _isReady;

    /// <summary>Cho biết toàn bộ bước seed (MacroSeeder, ProductCatalogSeeder, KnowledgePackLoader) đã hoàn tất hay chưa.</summary>
    public bool IsReady => _isReady;

    /// <summary>Thông báo lỗi khởi tạo nếu có (null nếu thành công hoặc đang chạy).</summary>
    public string? LastError { get; private set; }

    /// <summary>Đánh dấu cơ sở dữ liệu đã hoàn tất seed đầy đủ.</summary>
    public void MarkReady()
    {
        LastError = null;
        _isReady = true;
        _readyEvent.Set();
        _readyTcs.TrySetResult(true);
    }

    /// <summary>Ghi nhận lỗi trong quá trình seed nền.</summary>
    public void MarkFailed(string error)
    {
        LastError = error;
    }

    /// <summary>Chờ bất đồng bộ cho đến khi quá trình seed hoàn tất hoặc CancellationToken bị hủy.</summary>
    public async Task WaitForReadyAsync(CancellationToken ct = default)
    {
        if (_isReady) return;
        await _readyTcs.Task.WaitAsync(ct);
    }
}
