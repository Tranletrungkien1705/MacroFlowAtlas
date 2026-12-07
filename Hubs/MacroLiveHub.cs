using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.SignalR;

namespace MacroFlowAtlas.Hubs;

/// <summary>
/// SignalR Hub phát trực tiếp tỷ giá hối đoái, chỉ số Web3 Global Watch và tin tức kinh tế thế giới theo thời gian thực.
/// </summary>
public class MacroLiveHub : Hub
{
    private readonly RealtimeFeedState _state;
    private readonly ILogger<MacroLiveHub> _logger;

    /// <summary>Khởi tạo MacroLiveHub.</summary>
    public MacroLiveHub(RealtimeFeedState state, ILogger<MacroLiveHub> logger)
    {
        _state = state;
        _logger = logger;
    }

    /// <summary>Khi client kết nối, tăng bộ đếm và đẩy ngay snapshot mới nhất tới client.</summary>
    public override async Task OnConnectedAsync()
    {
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

    /// <summary>Khi client ngắt kết nối, giảm bộ đếm kết nối.</summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        int count = _state.DecrementClients();
        _logger.LogDebug("SignalR client disconnected ({ConnectionId}). Active clients: {Count}", Context.ConnectionId, count);
        await base.OnDisconnectedAsync(exception);
    }
}
