using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.SignalR;

namespace MacroFlowAtlas.Hubs;

/// <summary>
/// SignalR Hub phát trực tiếp tỷ giá hối đoái, chỉ số Web3 Global Watch và tin tức kinh tế thế giới theo thời gian thực.
/// Giới hạn tối đa 500 kết nối đồng thời để bảo vệ RAM trên Render Free.
/// </summary>
public class MacroLiveHub : Hub
{
    public const int MaxConcurrentConnections = 500;
    private const string CountedConnectionItemKey = "MacroLiveHub_Counted";
    private static int _activeConnections;

    private readonly RealtimeFeedState _state;
    private readonly ILogger<MacroLiveHub> _logger;

    /// <summary>Số kết nối SignalR đang hoạt động hiện tại.</summary>
    public static int ActiveConnections => Volatile.Read(ref _activeConnections);

    /// <summary>Khởi tạo MacroLiveHub.</summary>
    public MacroLiveHub(RealtimeFeedState state, ILogger<MacroLiveHub> logger)
    {
        _state = state;
        _logger = logger;
    }

    /// <summary>Khi client kết nối, kiểm tra giới hạn 500 kết nối, tăng bộ đếm và đẩy ngay snapshot mới nhất.</summary>
    public override async Task OnConnectedAsync()
    {
        int next = Interlocked.Increment(ref _activeConnections);
        if (next > MaxConcurrentConnections)
        {
            Interlocked.Decrement(ref _activeConnections);
            _logger.LogWarning(
                "Đã đạt giới hạn {Limit} kết nối SignalR đồng thời; từ chối {ConnectionId}.",
                MaxConcurrentConnections,
                Context.ConnectionId);
            Context.Abort();
            return;
        }

        Context.Items[CountedConnectionItemKey] = true;
        int count = _state.IncrementClients();
        _logger.LogDebug("SignalR client connected ({ConnectionId}). Active clients: {Count}", Context.ConnectionId, count);

        try
        {
            var snap = _state.GetSnapshot();
            await Clients.Caller.SendAsync("ReceiveLiveTick", snap);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không thể gửi snapshot khởi tạo tới SignalR client {ConnectionId}.", Context.ConnectionId);
        }

        await base.OnConnectedAsync();
    }

    /// <summary>Khi client ngắt kết nối, giảm bộ đếm kết nối nếu phiên đã được tính.</summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.ContainsKey(CountedConnectionItemKey))
        {
            while (true)
            {
                int current = Volatile.Read(ref _activeConnections);
                int target = Math.Max(0, current - 1);
                if (Interlocked.CompareExchange(ref _activeConnections, target, current) == current)
                {
                    break;
                }
            }

            int count = _state.DecrementClients();
            _logger.LogDebug("SignalR client disconnected ({ConnectionId}). Active clients: {Count}", Context.ConnectionId, count);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
