using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VinaCore.Core.SavedViews;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API Quản lý Chế độ xem đã lưu (/api/v1/views) tái sử dụng VinaSavedViewStore cho MacroFlowAtlas.
/// </summary>
[ApiController]
[Route("api/v1/views")]
public class ViewsController : ControllerBase
{
    private const string DefaultAppCode = "macroflowatlas";
    private readonly VinaSavedViewStore _store;

    public ViewsController(VinaSavedViewStore store)
    {
        _store = store;
    }

    [HttpGet]
    public async Task<IActionResult> ListViews(
        [FromQuery] string? appCode = DefaultAppCode,
        [FromQuery] string? screenKey = "workspace",
        CancellationToken ct = default)
    {
        var owner = ResolveOwnerKey();
        var items = await _store.ListAsync(owner, appCode ?? DefaultAppCode, screenKey ?? "workspace", ct);
        return Ok(new { items, count = items.Count });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> SaveView([FromBody] CreateSavedViewRequest request, CancellationToken ct = default)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { error = "INVALID_SAVED_VIEW", message = "Tên chế độ xem không được để trống." });
        }

        try
        {
            var owner = ResolveOwnerKey();
            var normalized = request with
            {
                AppCode = string.IsNullOrWhiteSpace(request.AppCode) ? DefaultAppCode : request.AppCode,
                ScreenKey = string.IsNullOrWhiteSpace(request.ScreenKey) ? "workspace" : request.ScreenKey
            };
            var saved = await _store.SaveAsync(owner, normalized, ct);
            return Ok(saved);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = "INVALID_SAVED_VIEW", message = ex.Message });
        }
    }

    [Authorize]
    [HttpPatch("{id}/pin")]
    public async Task<IActionResult> TogglePin(string id, [FromBody] TogglePinSavedViewRequest request, CancellationToken ct = default)
    {
        var owner = ResolveOwnerKey();
        var updated = await _store.SetPinnedAsync(owner, id, request?.IsPinned ?? true, IsAdmin(), ct);
        if (!updated)
        {
            return NotFound(new { error = "NOT_FOUND", message = "Không tìm thấy chế độ xem đã lưu." });
        }
        return Ok(new { id, isPinned = request?.IsPinned ?? true });
    }

    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteView(string id, CancellationToken ct = default)
    {
        var owner = ResolveOwnerKey();
        var deleted = await _store.DeleteAsync(owner, id, IsAdmin(), ct);
        if (!deleted)
        {
            return NotFound(new { error = "NOT_FOUND", message = "Không tìm thấy chế độ xem đã lưu để xóa." });
        }
        return Ok(new { id, deleted = true });
    }

    private string ResolveOwnerKey()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var uid = User.FindFirstValue("sub")
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("email")
                ?? User.FindFirstValue(ClaimTypes.Email);
            if (!string.IsNullOrWhiteSpace(uid)) return uid.Trim().ToLowerInvariant();
        }
        return "anonymous";
    }

    private bool IsAdmin()
        => User.Identity?.IsAuthenticated == true &&
           (User.IsInRole("Admin") || User.IsInRole("SuperAdmin"));
}
