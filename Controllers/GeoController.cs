using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API truy vấn cây địa lý đa cấp, chi tiết địa bàn kèm sản phẩm chủ lực và danh mục ngành 2 tầng.
/// </summary>
[ApiController]
[Route("api/v1/geo")]
public class GeoController : ControllerBase
{
    private readonly IGeoHierarchyService _geoService;
    private readonly IProductCatalogService _productService;
    private readonly IMacroFlowService _flowService;
    private readonly AppDbContext _db;

    /// <summary>Khởi tạo GeoController.</summary>
    public GeoController(
        IGeoHierarchyService geoService,
        IProductCatalogService productService,
        IMacroFlowService flowService,
        AppDbContext db)
    {
        _geoService = geoService;
        _productService = productService;
        _flowService = flowService;
        _db = db;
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

    /// <summary>
    /// Lấy chi tiết một địa bàn theo mã Code hoặc Id kèm cây phân cấp, chỉ số ngành và danh sách sản phẩm chủ lực (topProducts).
    /// </summary>
    [HttpGet("{code}/detail")]
    [HttpGet("/api/v1/regions/{id}/detail")]
    public async Task<IActionResult> GetRegionDetail(
        string? code,
        string? id,
        [FromQuery] int year = 2026,
        CancellationToken ct = default)
    {
        var key = !string.IsNullOrWhiteSpace(id) ? id.Trim() : (code?.Trim() ?? string.Empty);
        if (string.IsNullOrWhiteSpace(key))
        {
            return BadRequest(new { message = "Mã hoặc Id địa bàn không hợp lệ." });
        }

        GeoNode? region = null;
        if (int.TryParse(key, out int numericId))
        {
            region = await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == numericId, ct);
        }
        region ??= await _db.GeoNodes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code.ToUpper() == key.ToUpperInvariant(), ct);

        if (region == null)
        {
            return NotFound(new { message = $"Không tìm thấy địa bàn '{key}'." });
        }

        var breadcrumb = await _geoService.GetBreadcrumbAsync(region.Code, ct);
        var children = await _geoService.GetNodesAsync(null, region.Code, null, null, null, null, ct);
        var topProducts = await _productService.GetTopProductsForRegionAsync(region.Code, 12, ct);
        var metrics = await _flowService.GetMetricsByGeoAndYearAsync(region.Code, year, ct);

        return Ok(new RegionDetailResponseDto
        {
            Region = region,
            Breadcrumb = breadcrumb,
            Children = children,
            TopProducts = topProducts,
            SectorMetrics = metrics
        });
    }
}
