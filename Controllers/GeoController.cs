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
    private const int MaxMapTileBytes = 1024 * 1024;

    private static readonly HashSet<string> AllowedMapTilerStyles = new(StringComparer.Ordinal)
    {
        "dataviz-dark",
        "hybrid",
        "ocean",
        "streets-v2-dark",
        "backdrop"
    };

    private readonly IGeoHierarchyService _geoService;
    private readonly IProductCatalogService _productService;
    private readonly IMacroFlowService _flowService;
    private readonly IIndustryLifecycleService _lifecycleService;
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory? _httpClientFactory;

    /// <summary>Khởi tạo GeoController.</summary>
    public GeoController(
        IGeoHierarchyService geoService,
        IProductCatalogService productService,
        IMacroFlowService flowService,
        IIndustryLifecycleService lifecycleService,
        AppDbContext db,
        IHttpClientFactory? httpClientFactory = null)
    {
        _geoService = geoService;
        _productService = productService;
        _flowService = flowService;
        _lifecycleService = lifecycleService;
        _db = db;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Trả trạng thái cấu hình bản đồ nền từ máy chủ (tuyệt đối không trả MAPTILER_API_KEY thô ra trình duyệt).
    /// </summary>
    [HttpGet("/api/v1/map/config")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetMapConfig()
    {
        var key = Environment.GetEnvironmentVariable("MAPTILER_API_KEY")?.Trim() ?? string.Empty;
        var hasKey = !string.IsNullOrWhiteSpace(key);
        return Ok(new MapConfigDto
        {
            HasMapTiler = hasKey,
            DefaultStyle = hasKey ? "maptiler-dataviz-dark" : "esri-dark",
            TileProxyPrefix = "/api/v1/map/tiles"
        });
    }

    /// <summary>
    /// Proxy raster tile @2x MapTiler qua máy chủ để giữ bí mật MAPTILER_API_KEY.
    /// </summary>
    [HttpGet("/api/v1/map/tiles/{style}/{z:int}/{x:int}/{y:int}")]
    public async Task<IActionResult> GetMapTile(string style, int z, int x, int y, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(style) || !AllowedMapTilerStyles.Contains(style))
        {
            return BadRequest(new { message = "Style bản đồ không nằm trong danh sách cho phép." });
        }

        if (z < 0 || z > 18)
        {
            return BadRequest(new { message = "Mức zoom phải nằm trong khoảng 0..18." });
        }

        var maxCoord = 1 << z;
        if (x < 0 || y < 0 || x >= maxCoord || y >= maxCoord)
        {
            return BadRequest(new { message = "Tọa độ tile (x, y) vượt quá phạm vi của mức zoom." });
        }

        var key = Environment.GetEnvironmentVariable("MAPTILER_API_KEY")?.Trim();
        if (string.IsNullOrWhiteSpace(key))
        {
            return NotFound(new { message = "Máy chủ chưa cấu hình MAPTILER_API_KEY." });
        }

        if (_httpClientFactory == null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Tile proxy HTTP client chưa sẵn sàng." });
        }

        var upstreamUrl = $"https://api.maptiler.com/maps/{style}/256/{z}/{x}/{y}@2x.png?key={Uri.EscapeDataString(key)}";
        var client = _httpClientFactory.CreateClient("MapTilerTiles");
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(10));

        try
        {
            using var resp = await client.GetAsync(upstreamUrl, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
            if (!resp.IsSuccessStatusCode)
            {
                return StatusCode((int)resp.StatusCode);
            }

            if (resp.Content.Headers.ContentLength is > MaxMapTileBytes)
            {
                return StatusCode(StatusCodes.Status502BadGateway, new { message = "Kích thước tile vượt quá giới hạn 1 MB." });
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(timeoutCts.Token);
            using var ms = new MemoryStream();
            var buffer = new byte[16384];
            int totalBytes = 0;
            int bytesRead;
            while ((bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), timeoutCts.Token)) > 0)
            {
                totalBytes += bytesRead;
                if (totalBytes > MaxMapTileBytes)
                {
                    return StatusCode(StatusCodes.Status502BadGateway, new { message = "Kích thước tile vượt quá giới hạn 1 MB." });
                }
                ms.Write(buffer, 0, bytesRead);
            }

            var contentType = resp.Content.Headers.ContentType?.MediaType;
            if (string.IsNullOrWhiteSpace(contentType) || !contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                contentType = "image/png";
            }

            if (Response != null)
            {
                Response.Headers["Cache-Control"] = "public, max-age=86400";
            }
            return File(ms.ToArray(), contentType);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout, new { message = "Hết thời gian chờ phản hồi tile từ MapTiler." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { message = "Không thể kết nối tới máy chủ tile MapTiler." });
        }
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

    /// <summary>
    /// Lấy hồ sơ 8 nhóm ngành, 28 phân ngành, lịch sử chuyển đổi và dòng chảy xuất/nhập riêng biệt của quốc gia/địa bàn.
    /// </summary>
    [HttpGet("/api/v1/regions/{code}/industries")]
    public async Task<IActionResult> GetRegionIndustries(
        string code,
        [FromQuery] int year = 2026,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Mã địa bàn không được để trống." });
        }

        var normalized = code.Trim().ToUpperInvariant();
        var region = await _db.GeoNodes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code.ToUpper() == normalized, ct);

        if (region == null)
        {
            return NotFound(new { message = $"Không tìm thấy địa bàn '{code}'." });
        }

        var sectors = await _db.Sectors.AsNoTracking().ToListAsync(ct);
        var sectorMap = sectors.ToDictionary(s => s.Code, StringComparer.OrdinalIgnoreCase);

        var metrics = await _flowService.GetMetricsByGeoAndYearAsync(region.Code, year, ct);
        double totalGdp = Math.Round(metrics.Sum(m => m.GdpBillionUsd), 2);
        double avgGrowth = metrics.Count > 0
            ? Math.Round(metrics.Average(m => m.GrowthRatePct), 2)
            : 0;

        var sectorBreakdown = metrics
            .Select(m =>
            {
                sectorMap.TryGetValue(m.SectorCode, out var sec);
                double share = totalGdp > 0
                    ? Math.Round((m.GdpBillionUsd / totalGdp) * 100.0, 1)
                    : 12.5;
                return new RegionSectorBreakdownDto
                {
                    SectorCode = m.SectorCode,
                    SectorName = sec?.Name ?? m.SectorCode,
                    ColorHex = sec?.ColorHex ?? "#38bdf8",
                    SharePct = share,
                    GdpBillionUsd = Math.Round(m.GdpBillionUsd, 2),
                    GrowthRatePct = Math.Round(m.GrowthRatePct, 2),
                    IndexValue = Math.Round(m.IndexValue, 1),
                    EmploymentSharePct = Math.Round(m.EmploymentSharePct, 1),
                    ServiceImpactScore = Math.Round(m.ServiceImpactScore, 1)
                };
            })
            .OrderByDescending(x => x.SharePct)
            .ToList();

        // Truy vấn 28 phân ngành trực tiếp theo địa bàn (chỉ kế thừa từ cấp cha nếu là địa bàn cấp tỉnh/quận/phường Level >= 2)
        var subLookupCode = region.Code;
        var subMetrics = await _db.SubIndustryMetrics.AsNoTracking()
            .Where(x => x.GeoCode.ToUpper() == subLookupCode.ToUpper())
            .ToListAsync(ct);

        if (subMetrics.Count == 0 && region.Level >= 2 && !string.IsNullOrWhiteSpace(region.ParentCode))
        {
            var chain = await _geoService.GetBreadcrumbAsync(region.Code, ct);
            foreach (var ancestor in chain.AsEnumerable().Reverse())
            {
                subMetrics = await _db.SubIndustryMetrics.AsNoTracking()
                    .Where(x => x.GeoCode.ToUpper() == ancestor.Code.ToUpper())
                    .ToListAsync(ct);
                if (subMetrics.Count > 0)
                {
                    break;
                }
            }
        }

        int subTargetYear = subMetrics.Count > 0
            ? subMetrics.Select(x => x.Year).Distinct().OrderBy(y => Math.Abs((long)y - year)).First()
            : year;

        var subMetricMap = subMetrics
            .Where(x => x.Year == subTargetYear)
            .ToDictionary(x => x.SubIndustryCode, StringComparer.OrdinalIgnoreCase);

        var allSubDefs = await _db.SubIndustries.AsNoTracking().ToListAsync(ct);
        var shareFallbackTotal = sectorBreakdown.Sum(s => s.SharePct);
        var sectorShareMap = sectorBreakdown.ToDictionary(s => s.SectorCode, s => s.SharePct, StringComparer.OrdinalIgnoreCase);

        var subItems = allSubDefs.Select(sub =>
        {
            subMetricMap.TryGetValue(sub.Code, out var sm);
            sectorMap.TryGetValue(sub.SectorCode, out var sec);
            int siblings = Math.Max(1, allSubDefs.Count(x => x.SectorCode == sub.SectorCode));
            double secShare = sectorShareMap.TryGetValue(sub.SectorCode, out var ss) ? ss : (shareFallbackTotal > 0 ? 12.5 : 12.5);
            double sharePct = sm != null && sm.SharePct > 0
                ? Math.Round(sm.SharePct, 2)
                : Math.Round(secShare / siblings, 2);

            double growth = sm?.GrowthRatePct ?? (sub.MaturityStage == "Emerging" ? 12.0 : 6.0);
            double invScore = sm?.InvestmentScore ?? 65.0;
            string statusLabel = sub.MaturityStage == "Declining" || growth < 2.0
                ? "Tái cấu trúc"
                : (growth >= 12.0 || invScore >= 85.0)
                    ? "Đột phá"
                    : growth >= 5.5
                        ? "Tăng trưởng"
                        : "Ổn định";

            return new RegionSubIndustryDto
            {
                Code = sub.Code,
                Name = sub.Name,
                SectorCode = sub.SectorCode,
                SectorName = sec?.Name ?? sub.SectorCode,
                ColorHex = sec?.ColorHex ?? "#38bdf8",
                SharePct = sharePct,
                GrowthRatePct = Math.Round(growth, 2),
                InvestmentScore = Math.Round(invScore, 1),
                GlobalTrajectoryScore = Math.Round(sm?.GlobalTrajectoryScore ?? 75.0, 1),
                PolicySupportScore = Math.Round(sm?.PolicySupportScore ?? 35.0, 1),
                StatusLabel = statusLabel,
                Recommendation = sm?.Recommendation ?? (sub.Code == "CRYPTO_WEB3" ? "THEO DÕI TOÀN CẦU" : "THEO DÕI"),
                LocalMaturityNote = sm?.LocalMaturityNote ?? sub.Description,
                Rationale = sm?.Rationale ?? sub.Description,
                MaturityStage = sub.MaturityStage,
                AvgMarginPct = sub.AvgMarginPct
            };
        })
        .OrderByDescending(x => x.SharePct)
        .ThenByDescending(x => x.GrowthRatePct)
        .ToList();

        // Lịch sử chuyển dịch riêng của quốc gia này
        var transitions = await _db.IndustryTransitions.AsNoTracking()
            .Where(x => x.GeoCode.ToUpper() == region.Code.ToUpper())
            .OrderBy(x => x.FromYear)
            .ToListAsync(ct);

        if (transitions.Count == 0 && region.Level >= 2 && region.Code.StartsWith("VN", StringComparison.OrdinalIgnoreCase))
        {
            transitions = await _db.IndustryTransitions.AsNoTracking()
                .Where(x => x.GeoCode == "VN")
                .OrderBy(x => x.FromYear)
                .ToListAsync(ct);
        }
        else if (transitions.Count == 0 && region.Level <= 0)
        {
            transitions = await _db.IndustryTransitions.AsNoTracking()
                .Where(x => x.GeoCode == "WORLD")
                .OrderBy(x => x.FromYear)
                .ToListAsync(ct);
        }

        // Dòng chảy Xuất / Nhập theo năm gần nhất
        var flowYears = await _db.SectorFlowEdges.AsNoTracking()
            .Select(x => x.Year)
            .Distinct()
            .ToListAsync(ct);

        int flowYear = flowYears.Count > 0
            ? (flowYears.Contains(year) ? year : flowYears.OrderBy(y => Math.Abs((long)y - year)).First())
            : year;

        List<SectorFlowEdge> outEdges;
        List<SectorFlowEdge> inEdges;

        if (region.Code.Equals("WORLD", StringComparison.OrdinalIgnoreCase))
        {
            outEdges = await _db.SectorFlowEdges.AsNoTracking()
                .Where(x => x.Year == flowYear)
                .OrderByDescending(x => x.VolumeBillionUsd)
                .Take(28)
                .ToListAsync(ct);
            inEdges = new List<SectorFlowEdge>();
        }
        else
        {
            var codeUpper = region.Code.ToUpperInvariant();
            var childPrefix = codeUpper + "-";

            outEdges = await _db.SectorFlowEdges.AsNoTracking()
                .Where(x => x.Year == flowYear && x.SourceGeoCode.ToUpper() == codeUpper)
                .OrderByDescending(x => x.VolumeBillionUsd)
                .ToListAsync(ct);

            var directInEdges = await _db.SectorFlowEdges.AsNoTracking()
                .Where(x => x.Year == flowYear && x.TargetGeoCode.ToUpper() == codeUpper)
                .OrderByDescending(x => x.VolumeBillionUsd)
                .ToListAsync(ct);

            var childInEdges = region.Level == 1
                ? await _db.SectorFlowEdges.AsNoTracking()
                    .Where(x => x.Year == flowYear &&
                                x.TargetGeoCode.ToUpper().StartsWith(childPrefix) &&
                                !x.SourceGeoCode.ToUpper().StartsWith(childPrefix) &&
                                x.SourceGeoCode.ToUpper() != codeUpper)
                    .OrderByDescending(x => x.VolumeBillionUsd)
                    .AsNoTracking()
                    .ToListAsync(ct)
                : new List<SectorFlowEdge>();

            if (childInEdges.Count > 0)
            {
                var investorsWithProvincialTargets = childInEdges
                    .Select(x => x.SourceGeoCode.ToUpperInvariant())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                inEdges = childInEdges
                    .Concat(directInEdges.Where(x => !investorsWithProvincialTargets.Contains(x.SourceGeoCode.ToUpperInvariant())))
                    .OrderByDescending(x => x.VolumeBillionUsd)
                    .ToList();
            }
            else
            {
                inEdges = directInEdges;
            }
        }

        var enrichedOut = await _productService.EnrichFlowEdgesAsync(outEdges, ct);
        var enrichedIn = await _productService.EnrichFlowEdgesAsync(inEdges, ct);
        var topProducts = await _productService.GetTopProductsForRegionAsync(region.Code, 12, ct);

        return Ok(new RegionIndustriesResponseDto
        {
            Region = region,
            Year = metrics.FirstOrDefault()?.Year ?? year,
            TotalGdpBillionUsd = totalGdp,
            AvgGrowthRatePct = avgGrowth,
            Sectors = sectorBreakdown,
            SubIndustries = subItems,
            Transitions = transitions,
            OutboundFlows = enrichedOut,
            InboundFlows = enrichedIn,
            TopProducts = topProducts
        });
    }

    /// <summary>
    /// Lấy hồ sơ Chu kỳ Ngành 4 Giai đoạn (Đã lên / Đang lên / Có thể lên / Thu hẹp), Tỷ lệ chuyển đổi (%) và Sankey của một quốc gia/địa bàn.
    /// </summary>
    [HttpGet("/api/v1/regions/{code}/lifecycle")]
    public async Task<IActionResult> GetRegionLifecycle(
        string code,
        [FromQuery] int year = 2026,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Mã địa bàn không được để trống." });
        }

        var result = await _lifecycleService.GetCountryLifecycleAsync(code, year, ct);
        if (result == null)
        {
            return NotFound(new { message = $"Không tìm thấy địa bàn '{code}'." });
        }

        return Ok(result);
    }

    /// <summary>
    /// Lấy tóm tắt Chu kỳ Ngành và Tỷ lệ chuyển đổi (%) của Toàn cầu và toàn bộ 46+ quốc gia cho nhãn bản đồ &amp; Ma trận so sánh.
    /// </summary>
    [HttpGet("/api/v1/regions/lifecycle-summary")]
    public async Task<IActionResult> GetAllRegionLifecycleSummaries(
        [FromQuery] int year = 2026,
        CancellationToken ct = default)
    {
        var list = await _lifecycleService.GetAllCountrySummariesAsync(year, ct);
        return Ok(list);
    }
}
