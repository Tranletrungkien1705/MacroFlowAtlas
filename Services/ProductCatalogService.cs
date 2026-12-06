using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Dịch vụ truy vấn danh mục sản phẩm, chuỗi giá trị và gắn sản phẩm vào luồng dòng chảy / địa bàn.
/// </summary>
public class ProductCatalogService : IProductCatalogService
{
    private readonly AppDbContext _db;

    /// <summary>Khởi tạo ProductCatalogService.</summary>
    public ProductCatalogService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<ProductCatalogResponseDto> QueryProductsAsync(
        string? sectorCode = null,
        string? regionCode = null,
        string? era = null,
        string? q = null,
        string? verdict = null,
        CancellationToken ct = default)
    {
        bool isPg = _db.Database.IsNpgsql();
        var catalogTotalCount = await _db.EconomicProducts.AsNoTracking().CountAsync(ct);
        var query = _db.EconomicProducts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(sectorCode) &&
            !sectorCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var sec = sectorCode.Trim().ToUpperInvariant();
            query = query.Where(p => p.SectorCode == sec);
        }

        if (!string.IsNullOrWhiteSpace(verdict) &&
            !verdict.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var verd = verdict.Trim();
            var pattern = DbUtil.BuildContainsPattern(verd);
            query = isPg
                ? query.Where(p => EF.Functions.ILike(p.InvestmentVerdict, pattern, "\\"))
                : query.Where(p => EF.Functions.Like(p.InvestmentVerdict, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(era) &&
            !era.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var eraPattern = DbUtil.BuildContainsPattern(era.Trim());
            query = isPg
                ? query.Where(p => EF.Functions.ILike(p.EraTag, eraPattern, "\\"))
                : query.Where(p => EF.Functions.Like(p.EraTag, eraPattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            if (kw.Length > 120) kw = kw[..120];
            var pattern = DbUtil.BuildContainsPattern(kw);
            query = isPg
                ? query.Where(p =>
                    EF.Functions.ILike(p.NameVi, pattern, "\\") ||
                    EF.Functions.ILike(p.NameEn, pattern, "\\") ||
                    EF.Functions.ILike(p.Code, pattern, "\\") ||
                    EF.Functions.ILike(p.HsCode, pattern, "\\") ||
                    EF.Functions.ILike(p.SummaryVi, pattern, "\\") ||
                    EF.Functions.ILike(p.ActionableOpportunityVi, pattern, "\\") ||
                    EF.Functions.ILike(p.ReplacesProduct, pattern, "\\") ||
                    EF.Functions.ILike(p.NextGenReplacement, pattern, "\\"))
                : query.Where(p =>
                    EF.Functions.Like(p.NameVi, pattern, "\\") ||
                    EF.Functions.Like(p.NameEn, pattern, "\\") ||
                    EF.Functions.Like(p.Code, pattern, "\\") ||
                    EF.Functions.Like(p.HsCode, pattern, "\\") ||
                    EF.Functions.Like(p.SummaryVi, pattern, "\\") ||
                    EF.Functions.Like(p.ActionableOpportunityVi, pattern, "\\") ||
                    EF.Functions.Like(p.ReplacesProduct, pattern, "\\") ||
                    EF.Functions.Like(p.NextGenReplacement, pattern, "\\"));
        }

        var items = await query
            .OrderByDescending(p => p.Cagr2026To2036Pct)
            .ThenByDescending(p => p.MarketSizeUsdBn)
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(regionCode) &&
            !regionCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var candidates = await ResolveRegionHierarchyCodesAsync(regionCode.Trim(), ct);
            items = items
                .Select(p => new { Product = p, Score = ScoreRegionMatch(p.PrimaryRegions, candidates) })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Product.Cagr2026To2036Pct)
                .Select(x => x.Product)
                .ToList();
        }

        var topGrowth = items.OrderByDescending(p => p.Cagr2026To2036Pct).FirstOrDefault();

        var sectorBreakdown = items
            .GroupBy(p => p.SectorCode)
            .Select(g => new ProductSectorSummaryDto
            {
                SectorCode = g.Key,
                Count = g.Count(),
                TotalMarketSizeUsdBn = Math.Round(g.Sum(x => x.MarketSizeUsdBn), 1),
                AvgCagrPct = Math.Round(g.Average(x => x.Cagr2026To2036Pct), 1)
            })
            .OrderByDescending(x => x.TotalMarketSizeUsdBn)
            .ToList();

        var verdictBreakdown = items
            .GroupBy(p => p.InvestmentVerdict)
            .ToDictionary(g => g.Key, g => g.Count());

        return new ProductCatalogResponseDto
        {
            TotalCount = items.Count,
            CatalogTotalCount = catalogTotalCount,
            TotalMarketSizeUsdBn = Math.Round(items.Sum(p => p.MarketSizeUsdBn), 1),
            TopCagrPct = topGrowth?.Cagr2026To2036Pct ?? 0,
            TopGrowthProductName = topGrowth?.NameVi ?? string.Empty,
            AvgGrossMarginPct = items.Count > 0 ? Math.Round(items.Average(p => p.GrossMarginPct), 1) : 0,
            SectorBreakdown = sectorBreakdown,
            VerdictBreakdown = verdictBreakdown,
            Items = items
        };
    }

    /// <inheritdoc />
    public async Task<EconomicProduct?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var clean = code.Trim().ToUpperInvariant();
        return await _db.EconomicProducts.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == clean, ct);
    }

    /// <inheritdoc />
    public async Task<List<EconomicProduct>> GetTopProductsForRegionAsync(
        string geoCode,
        int limit = 10,
        CancellationToken ct = default)
    {
        var safeLimit = Math.Clamp(limit, 1, 50);
        var hierarchyCodes = await ResolveRegionHierarchyCodesAsync(geoCode, ct);
        var allProducts = await _db.EconomicProducts.AsNoTracking().ToListAsync(ct);

        return allProducts
            .Select(p => new
            {
                Product = p,
                Score = ScoreRegionMatch(p.PrimaryRegions, hierarchyCodes)
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Product.Cagr2026To2036Pct)
            .ThenByDescending(x => x.Product.MarketSizeUsdBn)
            .Take(safeLimit)
            .Select(x => x.Product)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<List<EnrichedFlowEdgeDto>> EnrichFlowEdgesAsync(
        IReadOnlyList<SectorFlowEdge> edges,
        CancellationToken ct = default)
    {
        if (edges.Count == 0)
        {
            return new List<EnrichedFlowEdgeDto>();
        }

        var products = await _db.EconomicProducts.AsNoTracking().ToListAsync(ct);
        var result = new List<EnrichedFlowEdgeDto>(edges.Count);

        foreach (var edge in edges)
        {
            var eraMatch = ResolveEraKeywordFromYear(edge.Year);
            var matched = products
                .Select(p => new
                {
                    Product = p,
                    Score = ScoreProductForEdge(p, edge, eraMatch)
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Product.Cagr2026To2036Pct)
                .Take(3)
                .Select(x => new ProductMiniDto
                {
                    Code = x.Product.Code,
                    NameVi = x.Product.NameVi,
                    HsCode = x.Product.HsCode,
                    SectorCode = x.Product.SectorCode,
                    Cagr2026To2036Pct = x.Product.Cagr2026To2036Pct,
                    MarketSizeUsdBn = x.Product.MarketSizeUsdBn,
                    GrossMarginPct = x.Product.GrossMarginPct,
                    InvestmentVerdict = x.Product.InvestmentVerdict
                })
                .ToList();

            result.Add(new EnrichedFlowEdgeDto
            {
                Id = edge.Id,
                Year = edge.Year,
                SectorCode = edge.SectorCode,
                SubIndustryCode = edge.SubIndustryCode,
                SourceGeoCode = edge.SourceGeoCode,
                TargetGeoCode = edge.TargetGeoCode,
                SourceLat = edge.SourceLat,
                SourceLng = edge.SourceLng,
                TargetLat = edge.TargetLat,
                TargetLng = edge.TargetLng,
                FlowIntensity = edge.FlowIntensity,
                VolumeBillionUsd = edge.VolumeBillionUsd,
                GrowthRatePct = edge.GrowthRatePct,
                DirectionLabel = edge.DirectionLabel,
                Narrative = edge.Narrative,
                FeaturedProducts = matched
            });
        }

        return result;
    }

    private async Task<List<string>> ResolveRegionHierarchyCodesAsync(string geoCode, CancellationToken ct)
    {
        var codes = new List<string>();
        var current = string.IsNullOrWhiteSpace(geoCode) ? "VN" : geoCode.Trim().ToUpperInvariant();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        while (!string.IsNullOrWhiteSpace(current) && visited.Add(current))
        {
            codes.Add(current);
            var node = await _db.GeoNodes.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Code.ToUpper() == current, ct);
            if (node == null)
            {
                // Hỗ trợ suy diễn cha theo dấu gạch ngang (ví dụ: VN-HN-CG-DV -> VN-HN-CG -> VN-HN -> VN)
                var lastDash = current.LastIndexOf('-');
                current = lastDash > 0 ? current[..lastDash] : string.Empty;
            }
            else
            {
                current = node.ParentCode?.Trim().ToUpperInvariant() ?? string.Empty;
            }
        }

        return codes;
    }

    private static int ScoreRegionMatch(string primaryRegionsCsv, IReadOnlyList<string> hierarchyCodes)
    {
        if (string.IsNullOrWhiteSpace(primaryRegionsCsv)) return 0;
        var tokens = primaryRegionsCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => t.ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Điểm ưu tiên giảm dần theo khoảng cách từ địa bàn con -> cha -> khu vực -> toàn cầu
        for (int i = 0; i < hierarchyCodes.Count; i++)
        {
            if (tokens.Contains(hierarchyCodes[i]))
            {
                return 100 - i * 18;
            }
        }

        if (tokens.Contains("WORLD"))
        {
            return 10;
        }

        return 0;
    }

    private static string ResolveEraKeywordFromYear(int year)
    {
        if (year < 500) return "Cổ đại";
        if (year < 1750) return "Trung đại";
        if (year < 1990) return "Công nghiệp";
        if (year >= 2027) return "Tương lai";
        return "Hiện đại";
    }

    private static int ScoreProductForEdge(EconomicProduct p, SectorFlowEdge edge, string eraKeyword)
    {
        int score = 0;

        if (string.Equals(p.SectorCode, edge.SectorCode, StringComparison.OrdinalIgnoreCase))
        {
            score += 40;
        }
        else if (edge.SectorCode == "SERVICES" && p.SectorCode == "SCIENCE")
        {
            score += 12;
        }
        else
        {
            return 0;
        }

        if (!string.IsNullOrWhiteSpace(edge.SubIndustryCode) &&
            string.Equals(p.SubIndustryCode, edge.SubIndustryCode, StringComparison.OrdinalIgnoreCase))
        {
            score += 35;
        }

        var regions = p.PrimaryRegions
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var srcCountry = ExtractTopGeoToken(edge.SourceGeoCode);
        var tgtCountry = ExtractTopGeoToken(edge.TargetGeoCode);

        if (regions.Contains(edge.SourceGeoCode) || regions.Contains(srcCountry)) score += 18;
        if (regions.Contains(edge.TargetGeoCode) || regions.Contains(tgtCountry)) score += 14;
        if (p.EraTag.Contains(eraKeyword, StringComparison.OrdinalIgnoreCase)) score += 15;
        if (p.InvestmentVerdict == "ĐẦU TƯ MẠNH") score += 6;

        return score;
    }

    private static string ExtractTopGeoToken(string geoCode)
    {
        if (string.IsNullOrWhiteSpace(geoCode)) return string.Empty;
        if (geoCode.StartsWith("REG-", StringComparison.OrdinalIgnoreCase)) return geoCode;
        var dash = geoCode.IndexOf('-');
        return dash > 0 ? geoCode[..dash] : geoCode;
    }
}
