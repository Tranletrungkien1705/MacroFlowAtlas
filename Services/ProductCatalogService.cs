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
    private readonly AdminAtlasService? _adminAtlas;

    /// <summary>Khởi tạo ProductCatalogService.</summary>
    public ProductCatalogService(AppDbContext db, AdminAtlasService? adminAtlas = null)
    {
        _db = db;
        _adminAtlas = adminAtlas;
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
            .AsNoTracking()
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
        var indexedProducts = products
            .Select(p => (
                Product: p,
                Regions: p.PrimaryRegions
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase)
            ))
            .ToList();
        var result = new List<EnrichedFlowEdgeDto>(edges.Count);

        foreach (var edge in edges)
        {
            var eraMatch = ResolveEraKeywordFromYear(edge.Year);
            var matched = indexedProducts
                .Select(entry => new
                {
                    entry.Product,
                    Score = ScoreProductForEdge(entry.Product, entry.Regions, edge, eraMatch)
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

            var (flowType, flowTypeLabelVi) = ClassifyFlowType(edge);

            var enriched = new EnrichedFlowEdgeDto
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
                FlowType = flowType,
                FlowTypeLabelVi = flowTypeLabelVi,
                FeaturedProducts = matched,
                VolumeChangePctVs2026 = edge.VolumeChangePctVs2026,
                Baseline2026VolumeUsdBn = edge.Baseline2026VolumeUsdBn > 0 ? edge.Baseline2026VolumeUsdBn : Math.Round(edge.VolumeBillionUsd, 2),
                ShiftStatus = string.IsNullOrWhiteSpace(edge.ShiftStatus) ? "STABLE" : edge.ShiftStatus,
                ShiftStatusLabelVi = string.IsNullOrWhiteSpace(edge.ShiftStatusLabelVi) ? "Ổn định" : edge.ShiftStatusLabelVi,
                ServiceImpactNote = edge.ServiceImpactNote ?? string.Empty,
                GeopoliticalThesis = edge.GeopoliticalThesis ?? string.Empty,
                ProjectionBreakdown = edge.ProjectionBreakdown
            };

            _adminAtlas?.EnrichFlowDestination(enriched);
            FlowEvidenceEnricher.Enrich(enriched);
            result.Add(enriched);
        }

        return result;
    }

    /// <summary>
    /// Phân loại bản chất luồng dòng chảy: Vận tải &amp; Logistics, Hạ tầng &amp; KCN, Vốn FDI &amp; Đầu tư, Chip/AI &amp; Công nghệ, hoặc Thương mại &amp; Năng lượng.
    /// </summary>
    public static (string Code, string LabelVi) ClassifyFlowType(SectorFlowEdge edge)
    {
        var sector = (edge.SectorCode ?? string.Empty).Trim().ToUpperInvariant();
        var sub = (edge.SubIndustryCode ?? string.Empty).Trim().ToUpperInvariant();
        var label = edge.DirectionLabel ?? string.Empty;
        var text = $"{label} {edge.Narrative}";

        if (sector == "TRANSPORT" ||
            sub is "MARITIME_SHIPPING" or "AVIATION_AIRCARGO" or "RAIL_FREIGHT" or "ROAD_LASTMILE_EV" or "PORT_ICD_3PL" or "SMART_COLD_LOGISTICS")
        {
            return ("TRANSPORT_LOGISTICS", "Vận tải & Logistics");
        }

        if (sector == "CONSTRUCTION" ||
            sub is "INFRASTRUCTURE_HIGHWAY" or "INDUSTRIAL_PARKS" or "SMART_URBAN" ||
            ContainsAny(label, "Hạ tầng", "Cảng", "Đường sắt", "Metro", "Sân bay", "KCN", "ODA", "Lưới điện"))
        {
            return ("INFRASTRUCTURE", "Hạ tầng & KCN");
        }

        // Ưu tiên Chip, AI & Công nghệ trước khớp từ khóa chung để không kéo các tuyến bán dẫn/AI sang FDI_CAPITAL
        if (sector == "SCIENCE" ||
            sub is "SEMICONDUCTOR" or "AI_AUTOMATION" or "CLOUD_CYBER" or "BIOPHARMA")
        {
            return ("TECH_AI", "Chip, AI & Công nghệ");
        }

        if (sector == "ECONOMY" ||
            ContainsAny(text, "FDI", "Vốn", "Đầu tư", "Quỹ", "Data Center", "Nhà máy", "Tổ hợp", "Fab", "VSIP", "Nearshoring"))
        {
            return ("FDI_CAPITAL", "Vốn FDI & Đầu tư");
        }

        return ("TRADE_GOODS", "Thương mại & Năng lượng");
    }

    private static bool ContainsAny(string haystack, params string[] needles)
    {
        if (string.IsNullOrEmpty(haystack)) return false;
        foreach (var n in needles)
        {
            if (haystack.Contains(n, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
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

    private static int ScoreProductForEdge(EconomicProduct p, HashSet<string> regions, SectorFlowEdge edge, string eraKeyword)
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

    /// <inheritdoc />
    public async Task<EconomicProduct> CreateProductAsync(UpsertEconomicProductRequest req, CancellationToken ct = default)
    {
        var code = (req.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 48)
        {
            throw new ArgumentException("Mã sản phẩm phải từ 1–48 ký tự.");
        }

        if (await _db.EconomicProducts.AnyAsync(p => p.Code == code, ct))
        {
            throw new InvalidOperationException($"Mã sản phẩm '{code}' đã tồn tại.");
        }

        var safeUrl = ValidateEvidenceHttpsUrl(req.EvidenceUrl);
        var entity = new EconomicProduct
        {
            Code = code,
            NameVi = req.NameVi.Trim(),
            NameEn = string.IsNullOrWhiteSpace(req.NameEn) ? req.NameVi.Trim() : req.NameEn.Trim(),
            HsCode = (req.HsCode ?? string.Empty).Trim(),
            SectorCode = req.SectorCode.Trim().ToUpperInvariant(),
            SubIndustryCode = req.SubIndustryCode.Trim().ToUpperInvariant(),
            EraTag = string.IsNullOrWhiteSpace(req.EraTag) ? "Hiện đại 2026" : req.EraTag.Trim(),
            PrimaryRegions = string.IsNullOrWhiteSpace(req.PrimaryRegions) ? "VN,WORLD" : req.PrimaryRegions.Trim().ToUpperInvariant(),
            ExportHub = (req.ExportHub ?? string.Empty).Trim(),
            ImportHub = (req.ImportHub ?? string.Empty).Trim(),
            MarketSizeUsdBn = req.MarketSizeUsdBn,
            GrossMarginPct = req.GrossMarginPct,
            Cagr2026To2036Pct = req.Cagr2026To2036Pct,
            ReplacesProduct = (req.ReplacesProduct ?? string.Empty).Trim(),
            NextGenReplacement = (req.NextGenReplacement ?? string.Empty).Trim(),
            ValueChainSummary = (req.ValueChainSummary ?? string.Empty).Trim(),
            ActionableOpportunityVi = req.ActionableOpportunityVi.Trim(),
            InvestmentVerdict = string.IsNullOrWhiteSpace(req.InvestmentVerdict) ? "TÍCH LŨY" : req.InvestmentVerdict.Trim().ToUpperInvariant(),
            EvidenceUrl = safeUrl,
            SummaryVi = req.SummaryVi.Trim(),
            ImageUrls = SanitizeMediaField(req.ImageUrls),
            VideoUrl = SanitizeMediaField(req.VideoUrl),
            PdfSpecUrl = SanitizeMediaField(req.PdfSpecUrl)
        };

        _db.EconomicProducts.Add(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    /// <inheritdoc />
    public async Task<EconomicProduct?> UpdateProductAsync(string code, UpsertEconomicProductRequest req, CancellationToken ct = default)
    {
        var clean = (code ?? string.Empty).Trim().ToUpperInvariant();
        var entity = await _db.EconomicProducts.FirstOrDefaultAsync(p => p.Code == clean, ct);
        if (entity == null) return null;

        var safeUrl = ValidateEvidenceHttpsUrl(req.EvidenceUrl);
        entity.NameVi = req.NameVi.Trim();
        entity.NameEn = string.IsNullOrWhiteSpace(req.NameEn) ? req.NameVi.Trim() : req.NameEn.Trim();
        entity.HsCode = (req.HsCode ?? string.Empty).Trim();
        entity.SectorCode = req.SectorCode.Trim().ToUpperInvariant();
        entity.SubIndustryCode = req.SubIndustryCode.Trim().ToUpperInvariant();
        entity.EraTag = string.IsNullOrWhiteSpace(req.EraTag) ? entity.EraTag : req.EraTag.Trim();
        entity.PrimaryRegions = string.IsNullOrWhiteSpace(req.PrimaryRegions) ? entity.PrimaryRegions : req.PrimaryRegions.Trim().ToUpperInvariant();
        entity.ExportHub = (req.ExportHub ?? string.Empty).Trim();
        entity.ImportHub = (req.ImportHub ?? string.Empty).Trim();
        entity.MarketSizeUsdBn = req.MarketSizeUsdBn;
        entity.GrossMarginPct = req.GrossMarginPct;
        entity.Cagr2026To2036Pct = req.Cagr2026To2036Pct;
        entity.ReplacesProduct = (req.ReplacesProduct ?? string.Empty).Trim();
        entity.NextGenReplacement = (req.NextGenReplacement ?? string.Empty).Trim();
        entity.ValueChainSummary = (req.ValueChainSummary ?? string.Empty).Trim();
        entity.ActionableOpportunityVi = req.ActionableOpportunityVi.Trim();
        entity.InvestmentVerdict = string.IsNullOrWhiteSpace(req.InvestmentVerdict) ? entity.InvestmentVerdict : req.InvestmentVerdict.Trim().ToUpperInvariant();
        entity.EvidenceUrl = safeUrl;
        entity.SummaryVi = req.SummaryVi.Trim();
        entity.ImageUrls = SanitizeMediaField(req.ImageUrls);
        entity.VideoUrl = SanitizeMediaField(req.VideoUrl);
        entity.PdfSpecUrl = SanitizeMediaField(req.PdfSpecUrl);

        await _db.SaveChangesAsync(ct);
        return entity;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteProductAsync(string code, CancellationToken ct = default)
    {
        var clean = (code ?? string.Empty).Trim().ToUpperInvariant();
        var entity = await _db.EconomicProducts.FirstOrDefaultAsync(p => p.Code == clean, ct);
        if (entity == null) return false;

        _db.EconomicProducts.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    private static string ValidateEvidenceHttpsUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "https://www.worldbank.org/en/country/vietnam";
        }
        var trimmed = raw.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
            uri.IsLoopback)
        {
            throw new ArgumentException("EvidenceUrl bắt buộc là URL https:// công khai hợp lệ.");
        }
        return trimmed.Length > 490 ? trimmed[..490] : trimmed;
    }

    private static string SanitizeMediaField(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var trimmed = raw.Trim();
        if (trimmed.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("vbscript:", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Media URL không hợp lệ.");
        }
        return trimmed;
    }
}
