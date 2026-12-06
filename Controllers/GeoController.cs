using MacroFlowAtlas.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API truy vấn cây địa lý đa cấp và danh mục ngành 2 tầng (8 Nhóm ngành -> 28 Phân ngành cụ thể).
/// </summary>
[ApiController]
[Route("api/v1/geo")]
public class GeoController : ControllerBase
{
    private readonly IGeoHierarchyService _geoService;

    /// <summary>Khởi tạo GeoController.</summary>
    public GeoController(IGeoHierarchyService geoService)
    {
        _geoService = geoService;
    }

    /// <summary>Lấy danh sách nút địa lý theo cấp hành chính, địa bàn cha hoặc vùng nhìn bản đồ.</summary>
    [HttpGet("nodes")]
    public async Task<IActionResult> GetNodes(
        [FromQuery] int? level,
        [FromQuery] string? parentCode,
        [FromQuery] double? minLat,
        [FromQuery] double? maxLat,
        [FromQuery] double? minLng,
        [FromQuery] double? maxLng,
        CancellationToken ct)
    {
        var nodes = await _geoService.GetNodesAsync(level, parentCode, minLat, maxLat, minLng, maxLng, ct);
        return Ok(nodes);
    }

    /// <summary>Lấy đường dẫn phân cấp đầy đủ (breadcrumb) từ Vùng Thế giới đến Xã/Phường.</summary>
    [HttpGet("{code}/breadcrumb")]
    public async Task<IActionResult> GetBreadcrumb(string code, CancellationToken ct)
    {
        var chain = await _geoService.GetBreadcrumbAsync(code, ct);
        if (chain.Count == 0)
        {
            return NotFound(new { message = $"Không tìm thấy địa bàn '{code}'." });
        }
        return Ok(chain);
    }

    /// <summary>Lấy danh mục 8 nhóm ngành cấp 1 chuẩn hóa cùng mã màu hiển thị Windy-style.</summary>
    [HttpGet("sectors")]
    public async Task<IActionResult> GetSectors(CancellationToken ct)
    {
        var sectors = await _geoService.GetSectorsAsync(ct);
        return Ok(sectors);
    }

    /// <summary>Lấy danh mục phân ngành cụ thể cấp 2 (có thể lọc theo sectorCode).</summary>
    [HttpGet("subindustries")]
    public async Task<IActionResult> GetSubIndustries([FromQuery] string? sectorCode = null, CancellationToken ct = default)
    {
        var list = await _geoService.GetSubIndustriesAsync(sectorCode, ct);
        return Ok(list);
    }
}
