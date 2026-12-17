using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API truy vấn và lưu trữ luồng dòng chảy vĩ mô (SectorFlowEdge), chỉ số ngành và cột mốc lịch sử.
/// </summary>
[ApiController]
[Route("api/v1/flows")]
public class FlowsController : ControllerBase
{
    private static readonly int[] AnchorCorridorYears = { 2010, 2020, 2026, 2031, 2036 };

    private static readonly HashSet<string> AllowedFlowTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ALL",
        "TRANSPORT_LOGISTICS",
        "FDI_CAPITAL",
        "INFRASTRUCTURE",
        "TECH_AI",
        "TRADE_GOODS"
    };

    private readonly IMacroFlowService _flowService;
    private readonly IProductCatalogService _productService;

    /// <summary>Khởi tạo FlowsController.</summary>
    public FlowsController(IMacroFlowService flowService, IProductCatalogService productService)
    {
        _flowService = flowService;
        _productService = productService;
    }

    /// <summary>Truy vấn danh sách luồng dòng chảy được lưu trữ trên DB server kèm sản phẩm tiêu biểu trên từng tuyến.</summary>
    [HttpGet]
    public async Task<IActionResult> GetFlows(
        [FromQuery] int year = 2026,
        [FromQuery] string? sector = "ALL",
        [FromQuery] int? level = null,
        [FromQuery] string? parentCode = null,
        [FromQuery] string? subIndustry = null,
        [FromQuery] string? flowType = "ALL",
        CancellationToken ct = default)
    {
        var normalizedFlowType = string.IsNullOrWhiteSpace(flowType)
            ? "ALL"
            : flowType.Trim().ToUpperInvariant();

        if (!AllowedFlowTypes.Contains(normalizedFlowType))
        {
            return BadRequest(new
            {
                message = $"Loại luồng '{flowType?.Trim()}' không hợp lệ. Giá trị cho phép: ALL, TRANSPORT_LOGISTICS, FDI_CAPITAL, INFRASTRUCTURE, TECH_AI, TRADE_GOODS."
            });
        }

        var flows = await _flowService.GetFlowsAsync(year, sector, level, parentCode, subIndustry, ct);

        // Lọc theo loại luồng trước khi enrich để tiết kiệm CPU và truy vấn sản phẩm
        if (normalizedFlowType != "ALL")
        {
            flows = flows
                .Where(edge => string.Equals(
                    ProductCatalogService.ClassifyFlowType(edge).Code,
                    normalizedFlowType,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Với năm không phải mốc neo (VD: 2022..2025, 2027..2030, 2032..2035), snap sang năm neo gần nhất nếu loại luồng bị rỗng
            if (flows.Count == 0 && !AnchorCorridorYears.Contains(year))
            {
                var anchorYear = AnchorCorridorYears
                    .OrderBy(y => Math.Abs((long)y - year))
                    .First();
                var anchorFlows = await _flowService.GetFlowsAsync(anchorYear, sector, level, parentCode, subIndustry, ct);
                flows = anchorFlows
                    .Where(edge => string.Equals(
                        ProductCatalogService.ClassifyFlowType(edge).Code,
                        normalizedFlowType,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
        }

        var enriched = await _productService.EnrichFlowEdgesAsync(flows, ct);
        return Ok(enriched);
    }

    /// <summary>Thêm mới hoặc cập nhật hàng loạt luồng dòng chảy trực tiếp vào cơ sở dữ liệu server.</summary>
    [Authorize]
    [HttpPost("batch")]
    public async Task<IActionResult> UpsertBatch(
        [FromBody] List<FlowEdgeUpsertRequest> requests,
        CancellationToken ct)
    {
        if (requests == null || requests.Count == 0)
        {
            return BadRequest(new { message = "Danh sách luồng không được để trống." });
        }

        var saved = await _flowService.UpsertFlowBatchAsync(requests, ct);
        return Ok(new { count = saved.Count, items = saved });
    }

    /// <summary>Lấy bộ chỉ số của toàn bộ 8 nhóm ngành tại một địa bàn và năm bất kỳ.</summary>
    [HttpGet("metrics")]
    public async Task<IActionResult> GetMetrics(
        [FromQuery] string geoCode = "VN",
        [FromQuery] int year = 2026,
        CancellationToken ct = default)
    {
        var metrics = await _flowService.GetMetricsByGeoAndYearAsync(geoCode, year, ct);
        return Ok(metrics);
    }

    /// <summary>Lấy danh sách các sự kiện lịch sử và cột mốc dự báo vĩ mô.</summary>
    [HttpGet("events")]
    public async Task<IActionResult> GetEvents(
        [FromQuery] int? year = null,
        [FromQuery] string? era = null,
        [FromQuery] string? geoCode = null,
        CancellationToken ct = default)
    {
        var events = await _flowService.GetEventsAsync(year, era, geoCode, ct);
        return Ok(events);
    }

    /// <summary>Lấy danh sách các mốc năm có sẵn trên trục thời gian (-3000 đến 2036).</summary>
    [HttpGet("timeline")]
    public async Task<IActionResult> GetTimeline(CancellationToken ct)
    {
        var years = await _flowService.GetTimelineYearsAsync(ct);
        return Ok(years);
    }

    /// <summary>Danh sách Hành lang dòng vốn phân trang chuẩn 15 / 25 / 50 (Master CRUD).</summary>
    [HttpGet("corridors")]
    public async Task<IActionResult> GetCorridorsPaged(
        [FromQuery] int? year = null,
        [FromQuery] string? sector = null,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var paged = await _flowService.GetCorridorsPagedAsync(year, sector, q, page, pageSize, ct);
        return Ok(paged);
    }

    /// <summary>Tạo mới một hành lang dòng vốn (Master CRUD).</summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateCorridor([FromBody] FlowEdgeUpsertRequest request, CancellationToken ct = default)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.SourceGeoCode) || string.IsNullOrWhiteSpace(request.TargetGeoCode))
        {
            return BadRequest(new { message = "Mã địa bàn nguồn và đích là bắt buộc." });
        }
        var created = await _flowService.CreateCorridorAsync(request, ct);
        return Ok(created);
    }

    /// <summary>Cập nhật hành lang dòng vốn theo Id (Master CRUD).</summary>
    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCorridor(int id, [FromBody] FlowEdgeUpsertRequest request, CancellationToken ct = default)
    {
        var updated = await _flowService.UpdateCorridorAsync(id, request, ct);
        if (updated == null) return NotFound(new { message = $"Không tìm thấy hành lang #{id}." });
        return Ok(updated);
    }

    /// <summary>Xóa hành lang dòng vốn theo Id (Master CRUD).</summary>
    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCorridor(int id, CancellationToken ct = default)
    {
        var deleted = await _flowService.DeleteCorridorAsync(id, ct);
        if (!deleted) return NotFound(new { message = $"Không tìm thấy hành lang #{id}." });
        return NoContent();
    }
}
