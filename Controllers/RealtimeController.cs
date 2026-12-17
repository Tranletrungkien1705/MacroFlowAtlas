using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API đọc và làm mới dữ liệu kinh tế thời gian thực (FX, Web3 Global Watch, Tin tức Kinh tế RSS).
/// </summary>
[ApiController]
[Route("api/v1/realtime")]
public class RealtimeController : ControllerBase
{
    private readonly RealtimeFeedState _state;
    private readonly RealtimeMacroFeedService _feedService;

    /// <summary>Khởi tạo RealtimeController.</summary>
    public RealtimeController(RealtimeFeedState state, RealtimeMacroFeedService feedService)
    {
        _state = state;
        _feedService = feedService;
    }

    /// <summary>Lấy snapshot dữ liệu thời gian thực mới nhất.</summary>
    [HttpGet("snapshot")]
    public IActionResult GetSnapshot()
    {
        return Ok(_state.GetSnapshot());
    }

    /// <summary>Kích hoạt làm mới dữ liệu trực tiếp ngay lập tức (có cooldown 15 giây) và phát qua SignalR.</summary>
    [Authorize]
    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshNow(CancellationToken ct)
    {
        var snap = await _feedService.RefreshNowAsync(ct);
        return Ok(snap);
    }
}
