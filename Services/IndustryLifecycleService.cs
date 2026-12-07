using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Động cơ phân tích Chu kỳ Ngành 4 Giai đoạn (Đã lên / Đang lên / Có thể lên / Thu hẹp),
/// Tỷ lệ Chuyển đổi Cơ cấu (%) và Dữ liệu Sankey theo từng quốc gia &amp; địa bàn.
/// Kết hợp hồ sơ đặc thù 46+ quốc gia với số liệu DB thực tế (SectorAnnualMetric, SubIndustryMetric,
/// IndustryTransition, SectorFlowEdge, EconomicProduct).
/// </summary>
public partial class IndustryLifecycleService : IIndustryLifecycleService
{
    private readonly AppDbContext _db;
    private readonly IGeoHierarchyService _geoService;

    private static readonly Dictionary<string, string> SectorColorMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SERVICES"] = "#38bdf8",
        ["ECONOMY"] = "#f59e0b",
        ["HEALTHCARE"] = "#f43f5e",
        ["SCIENCE"] = "#a855f7",
        ["CONSTRUCTION"] = "#fb923c",
        ["INDUSTRY"] = "#6366f1",
        ["AGRICULTURE"] = "#22c55e",
        ["ENERGY"] = "#eab308",
        ["TRANSPORT"] = "#06b6d4"
    };

    /// <summary>Khởi tạo dịch vụ Chu kỳ &amp; Chuyển đổi Ngành.</summary>
    public IndustryLifecycleService(AppDbContext db, IGeoHierarchyService geoService)
    {
        _db = db;
        _geoService = geoService;
    }

    /// <inheritdoc />
    public async Task<CountryLifecycleResponseDto?> GetCountryLifecycleAsync(
        string geoCode,
        int year = 2026,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(geoCode)) return null;
        var key = geoCode.Trim().ToUpperInvariant();

        var region = await _db.GeoNodes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code.ToUpper() == key, ct);

        if (region == null) return null;

        // Xác định mã hồ sơ quốc gia chuẩn (hỗ trợ cấp Tỉnh/Quận/Phường kế thừa quốc gia cha + đặc sản địa phương)
        string profileKey = await ResolveProfileKeyAsync(region, ct);
        var profile = GetProfile(profileKey, region);

        // Nạp số liệu DB thực tế của địa bàn (SectorAnnualMetric, SubIndustryMetric, IndustryTransition, SectorFlowEdge, EconomicProduct)
        var sectorMetrics = await LoadNearestYearSectorMetricsAsync(region.Code, year, ct);
        if (sectorMetrics.Count == 0 && !string.Equals(profileKey, region.Code, StringComparison.OrdinalIgnoreCase))
        {
            sectorMetrics = await LoadNearestYearSectorMetricsAsync(profileKey, year, ct);
        }

        double totalGdp = Math.Max(15.0, sectorMetrics.Sum(m => m.GdpBillionUsd));
        var sectorLookup = sectorMetrics.ToDictionary(m => m.SectorCode, StringComparer.OrdinalIgnoreCase);

        var subMetrics = await LoadNearestYearSubMetricsAsync(region.Code, profileKey, year, ct);
        var subLookup = subMetrics.ToDictionary(m => m.SubIndustryCode, StringComparer.OrdinalIgnoreCase);

        var transitions = await _db.IndustryTransitions.AsNoTracking()
            .Where(x => x.GeoCode.ToUpper() == region.Code.ToUpper() || x.GeoCode.ToUpper() == profileKey.ToUpper())
            .OrderByDescending(x => x.ToYear)
            .ToListAsync(ct);

        var flowVolumeSum = await _db.SectorFlowEdges.AsNoTracking()
            .Where(x => (x.SourceGeoCode.ToUpper() == region.Code.ToUpper() ||
                         x.TargetGeoCode.ToUpper() == region.Code.ToUpper() ||
                         x.SourceGeoCode.ToUpper() == profileKey.ToUpper() ||
                         x.TargetGeoCode.ToUpper() == profileKey.ToUpper()) &&
                        x.Year >= 2020)
            .SumAsync(x => (double?)x.VolumeBillionUsd, ct) ?? 0;

        var products = await _db.EconomicProducts.AsNoTracking()
            .Where(p => p.PrimaryRegions.ToUpper().Contains(profileKey.ToUpper()))
            .OrderByDescending(p => p.Cagr2026To2036Pct)
            .Take(8)
            .ToListAsync(ct);

        // Điều biến nhẹ theo mốc thời gian (2020 / 2026 / 2036)
        double yearShiftFactor = year switch
        {
            < 1995 => 0.48,
            < 2015 => 0.76,
            <= 2023 => 0.92,
            <= 2027 => 1.0,
            <= 2032 => 1.12,
            _ => 1.24
        };

        double dbTransitionBoost = transitions.Count > 0
            ? Math.Clamp((transitions.Average(t => t.CapitalShiftPct) - 65.0) * 0.14, -4.0, 5.5)
            : 0.0;

        double overallConv = Math.Round(Math.Clamp(profile.ConversionRatePct * (year >= 2027 ? 1.06 : 1.0) + dbTransitionBoost, 42.0, 91.5), 1);

        double localScaleRatio = region.Level >= 2
            ? Math.Clamp(totalGdp / Math.Max(50.0, profile.BaseGdpUsdBn), 0.04, 0.45)
            : 1.0;

        double capitalShifted = Math.Round(
            Math.Max(1.8, (totalGdp * (overallConv / 100.0) * 0.28 + flowVolumeSum * 0.035) * yearShiftFactor * (region.Level >= 2 ? localScaleRatio : 1.0)),
            1);

        double laborShifted = Math.Round(Math.Clamp(profile.LaborShiftedPct * (year >= 2027 ? 1.08 : 1.0), 18.0, 68.0), 1);

        var matured = BuildMaturedItems(profile, sectorLookup, year);
        var rising = BuildRisingItems(profile, sectorLookup, subLookup, region, year);
        var emerging = BuildEmergingItems(profile, products, year);
        var declining = BuildDecliningItems(profile, sectorLookup, year);

        // Tùy biến điểm nhấn địa phương cho cấp Tỉnh/Quận/Phường Việt Nam (Level >= 2)
        ApplyLocalSpecialtyIfSubNational(region, rising, emerging);

        var sankeyLinks = BuildSankeyLinks(matured, declining, rising, emerging, capitalShifted, transitions);

        var topRising = rising.OrderByDescending(x => x.GrowthPct).FirstOrDefault();
        var topEmerging = emerging.OrderByDescending(x => x.BreakoutProbabilityPct).FirstOrDefault();

        string headline = region.Level >= 2
            ? $"{region.Name}: {profile.HeadlineVi} (Trọng tâm địa phương: {topRising?.Name ?? "Công nghệ & Dịch vụ"})"
            : profile.HeadlineVi;

        return new CountryLifecycleResponseDto
        {
            GeoCode = region.Code,
            GeoName = region.Name,
            Year = year,
            TopRisingSector = topRising?.Name ?? profile.TopRisingShort,
            TopRisingGrowthPct = topRising?.GrowthPct ?? profile.TopRisingGrowthPct,
            ConversionRatePct = overallConv,
            EmergingHeadline = topEmerging != null
                ? $"{topEmerging.Name} ({topEmerging.BreakoutProbabilityPct:0}% bứt phá)"
                : profile.TopEmergingName,
            ConversionSummary = new ConversionSummaryDto
            {
                OverallConversionRatePct = overallConv,
                CapitalShiftedUsdBn = capitalShifted,
                LaborShiftedPct = laborShifted,
                DominantShiftHeadlineVi = headline
            },
            Matured = matured,
            Rising = rising,
            Emerging = emerging,
            Declining = declining,
            SankeyLinks = sankeyLinks
        };
    }

    /// <inheritdoc />
    public async Task<List<CountryLifecycleSummaryDto>> GetAllCountrySummariesAsync(
        int year = 2026,
        CancellationToken ct = default)
    {
        var nodes = await _db.GeoNodes.AsNoTracking()
            .Where(x => x.Level == -1 || x.Level == 1)
            .ToListAsync(ct);

        var metrics = await _db.SectorAnnualMetrics.AsNoTracking()
            .Where(x => x.Year == year || x.Year == 2026)
            .ToListAsync(ct);

        var gdpByGeo = metrics
            .GroupBy(x => x.GeoCode.ToUpperInvariant())
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    int targetY = g.Select(m => m.Year).Distinct().OrderBy(y => Math.Abs((long)y - year)).First();
                    return g.Where(m => m.Year == targetY).Sum(m => m.GdpBillionUsd);
                },
                StringComparer.OrdinalIgnoreCase);

        double yearFactor = year >= 2027 ? 1.06 : (year < 2020 ? 0.85 : 1.0);
        var list = new List<CountryLifecycleSummaryDto>(nodes.Count);

        foreach (var node in nodes)
        {
            var profile = GetProfile(node.Code.ToUpperInvariant(), node);
            double gdp = gdpByGeo.TryGetValue(node.Code, out var gVal) && gVal > 0 ? gVal : profile.BaseGdpUsdBn;
            double conv = Math.Round(Math.Clamp(profile.ConversionRatePct * (year >= 2027 ? 1.05 : 1.0), 42.0, 91.5), 1);
            double capShift = Math.Round(Math.Max(3.5, gdp * (conv / 100.0) * 0.28 * yearFactor), 1);
            double topGrowth = Math.Round(profile.TopRisingGrowthPct * (year >= 2027 ? 1.08 : 1.0), 1);

            list.Add(new CountryLifecycleSummaryDto
            {
                GeoCode = node.Code,
                GeoName = node.Name,
                Level = node.Level,
                ConversionRatePct = conv,
                CapitalShiftedUsdBn = capShift,
                LaborShiftedPct = profile.LaborShiftedPct,
                TopMaturedSector = profile.Matured[0].Name,
                TopRisingSector = profile.Rising[0].Name,
                TopRisingShort = profile.TopRisingShort,
                TopRisingGrowthPct = topGrowth,
                TopEmergingSector = profile.Emerging[0].Name,
                TopEmergingProbPct = profile.Emerging[0].BreakoutProbabilityPct,
                EmergingHeadline = $"{profile.Emerging[0].Name} ({profile.Emerging[0].BreakoutProbabilityPct:0}%)",
                DominantShiftHeadlineVi = profile.HeadlineVi
            });
        }

        return list
            .OrderBy(x => x.GeoCode == "WORLD" ? 0 : 1)
            .ThenByDescending(x => x.ConversionRatePct)
            .ToList();
    }

    private async Task<string> ResolveProfileKeyAsync(GeoNode region, CancellationToken ct)
    {
        var codeUpper = region.Code.ToUpperInvariant();
        if (Profiles.ContainsKey(codeUpper)) return codeUpper;

        if (region.Level >= 2 || codeUpper.StartsWith("VN-", StringComparison.OrdinalIgnoreCase))
        {
            var chain = await _geoService.GetBreadcrumbAsync(region.Code, ct);
            foreach (var anc in chain.AsEnumerable().Reverse())
            {
                var ancUpper = anc.Code.ToUpperInvariant();
                if (Profiles.ContainsKey(ancUpper)) return ancUpper;
            }
            if (codeUpper.StartsWith("VN", StringComparison.OrdinalIgnoreCase)) return "VN";
        }

        if (codeUpper.StartsWith("REG-", StringComparison.OrdinalIgnoreCase))
        {
            return codeUpper switch
            {
                "REG-SEA" => "VN",
                "REG-EA" => "CN",
                "REG-NA" => "US",
                "REG-EU" => "DE",
                "REG-EURASIA" => "RU",
                "REG-SAME" => "IN",
                "REG-LAF" => "BR",
                _ => "WORLD"
            };
        }

        return "WORLD";
    }

    private async Task<List<SectorAnnualMetric>> LoadNearestYearSectorMetricsAsync(
        string geoCode,
        int year,
        CancellationToken ct)
    {
        var all = await _db.SectorAnnualMetrics.AsNoTracking()
            .Where(x => x.GeoCode.ToUpper() == geoCode.ToUpper())
            .ToListAsync(ct);

        if (all.Count == 0) return all;
        int nearest = all.Select(x => x.Year).Distinct().OrderBy(y => Math.Abs((long)y - year)).First();
        return all.Where(x => x.Year == nearest).ToList();
    }

    private async Task<List<SubIndustryMetric>> LoadNearestYearSubMetricsAsync(
        string geoCode,
        string fallbackGeo,
        int year,
        CancellationToken ct)
    {
        var all = await _db.SubIndustryMetrics.AsNoTracking()
            .Where(x => x.GeoCode.ToUpper() == geoCode.ToUpper())
            .ToListAsync(ct);

        if (all.Count == 0 && !string.Equals(geoCode, fallbackGeo, StringComparison.OrdinalIgnoreCase))
        {
            all = await _db.SubIndustryMetrics.AsNoTracking()
                .Where(x => x.GeoCode.ToUpper() == fallbackGeo.ToUpper())
                .ToListAsync(ct);
        }

        if (all.Count == 0) return all;
        int nearest = all.Select(x => x.Year).Distinct().OrderBy(y => Math.Abs((long)y - year)).First();
        return all.Where(x => x.Year == nearest).ToList();
    }

    private static List<MaturedIndustryItemDto> BuildMaturedItems(
        CountryLifecycleProfile profile,
        Dictionary<string, SectorAnnualMetric> sectorLookup,
        int year)
    {
        double yrAdj = year >= 2027 ? 1.05 : 1.0;
        return profile.Matured.Select(m =>
        {
            double dbShareDelta = sectorLookup.TryGetValue(m.SectorCode, out var sm)
                ? Math.Clamp((sm.GrowthRatePct - 2.0) * 0.15, -1.2, 1.2)
                : 0;
            return new MaturedIndustryItemDto
            {
                Name = m.Name,
                SectorCode = m.SectorCode,
                SharePct = Math.Round(Math.Max(2.0, m.SharePct - (year >= 2027 ? 1.4 : 0)), 1),
                GrowthPct = Math.Round(m.GrowthPct + dbShareDelta, 1),
                OutflowConversionPct = Math.Round(Math.Min(92.0, m.OutflowConversionPct * yrAdj), 1),
                ReplacedBy = m.ReplacedBy,
                ReasonVi = m.ReasonVi
            };
        }).ToList();
    }

    private static List<RisingIndustryItemDto> BuildRisingItems(
        CountryLifecycleProfile profile,
        Dictionary<string, SectorAnnualMetric> sectorLookup,
        Dictionary<string, SubIndustryMetric> subLookup,
        GeoNode region,
        int year)
    {
        double yrBoost = year >= 2027 ? 1.09 : (year < 2020 ? 0.82 : 1.0);
        return profile.Rising.Select(r =>
        {
            double dbBonus = sectorLookup.TryGetValue(r.SectorCode, out var sm)
                ? Math.Clamp(sm.GrowthRatePct * 0.12, -1.5, 2.5)
                : 0;
            return new RisingIndustryItemDto
            {
                Name = r.Name,
                SectorCode = r.SectorCode,
                SharePct = Math.Round(r.SharePct + (year >= 2027 ? 1.8 : 0), 1),
                GrowthPct = Math.Round((r.GrowthPct + dbBonus) * yrBoost, 1),
                InflowConversionPct = Math.Round(Math.Min(94.0, r.InflowConversionPct * (year >= 2027 ? 1.04 : 1.0)), 1),
                GrossMarginPct = r.GrossMarginPct,
                ReasonVi = r.ReasonVi,
                EvidenceUrl = EnsureHttpsUrl(r.EvidenceUrl)
            };
        }).ToList();
    }

    private static List<EmergingIndustryItemDto> BuildEmergingItems(
        CountryLifecycleProfile profile,
        List<EconomicProduct> products,
        int year)
    {
        double probBump = year >= 2027 ? 4.5 : 0;
        var list = profile.Emerging.Select(e =>
        {
            string verdict = e.Name.Contains("Crypto", StringComparison.OrdinalIgnoreCase) ||
                             e.Name.Contains("Web3", StringComparison.OrdinalIgnoreCase) ||
                             e.Name.Contains("RWA", StringComparison.OrdinalIgnoreCase)
                ? "THEO DÕI TOÀN CẦU"
                : e.InvestmentVerdict;

            return new EmergingIndustryItemDto
            {
                Name = e.Name,
                SectorCode = e.SectorCode,
                BreakoutProbabilityPct = Math.Round(Math.Clamp(e.BreakoutProbabilityPct + probBump, 65.0, 95.0), 1),
                ProjectedCagrPct = e.ProjectedCagrPct,
                CapitalTier = e.CapitalTier,
                ReplacesWhat = e.ReplacesWhat,
                ActionableOpportunityVi = e.ActionableOpportunityVi,
                InvestmentVerdict = verdict,
                EvidenceUrl = EnsureHttpsUrl(e.EvidenceUrl)
            };
        }).ToList();

        // Đảm bảo có ít nhất 1 cơ hội Crypto/Web3 RWA trung lập theo chuẩn thế giới nếu danh sách dưới 6 mục
        if (list.Count < 6 && !list.Any(x => x.InvestmentVerdict == "THEO DÕI TOÀN CẦU"))
        {
            var topProd = products.FirstOrDefault(p => p.SectorCode == "ECONOMY");
            list.Add(new EmergingIndustryItemDto
            {
                Name = "Tokenization Tài sản Thực (RWA) & Thanh toán Web3 Xuyên biên giới",
                SectorCode = "ECONOMY",
                BreakoutProbabilityPct = 74.0,
                ProjectedCagrPct = 26.5,
                CapitalTier = "Trung bình · Quỹ tổ chức",
                ReplacesWhat = "Thanh toán liên ngân hàng chậm trễ & chứng khoán hóa giấy",
                ActionableOpportunityVi = topProd?.ActionableOpportunityVi ?? "Theo dõi chuẩn MiCA EU, MAS Singapore & ETF tổ chức Mỹ để đón đầu hạ tầng lưu ký số và RWA.",
                InvestmentVerdict = "THEO DÕI TOÀN CẦU",
                EvidenceUrl = "https://www.bis.org/publ/arpdf/ar2024e3.htm"
            });
        }

        return list;
    }

    private static List<DecliningIndustryItemDto> BuildDecliningItems(
        CountryLifecycleProfile profile,
        Dictionary<string, SectorAnnualMetric> sectorLookup,
        int year)
    {
        return profile.Declining.Select(d => new DecliningIndustryItemDto
        {
            Name = d.Name,
            SectorCode = d.SectorCode,
            SharePct = Math.Round(Math.Max(1.0, d.SharePct - (year >= 2027 ? 1.5 : 0)), 1),
            DeclineRatePct = d.DeclineRatePct,
            AbsorbedBy = d.AbsorbedBy,
            AbsorptionRatePct = d.AbsorptionRatePct,
            ReasonVi = d.ReasonVi
        }).ToList();
    }

    private static void ApplyLocalSpecialtyIfSubNational(
        GeoNode region,
        List<RisingIndustryItemDto> rising,
        List<EmergingIndustryItemDto> emerging)
    {
        if (region.Level < 2) return;
        var upper = region.Code.ToUpperInvariant();

        if (upper.StartsWith("VN-HN", StringComparison.OrdinalIgnoreCase))
        {
            rising.Insert(0, new RisingIndustryItemDto
            {
                Name = "R&D AI Tác nhân, Phần mềm Doanh nghiệp & Kinh tế Tri thức Thủ đô",
                SectorCode = "SCIENCE",
                SharePct = 18.4,
                GrowthPct = 24.6,
                InflowConversionPct = 78.0,
                GrossMarginPct = 46.0,
                ReasonVi = $"{region.Name} tập trung cụm đại học Bách Khoa/Quốc gia và khu CNC Hòa Lạc dẫn dắt R&D AI.",
                EvidenceUrl = "https://www.worldbank.org/en/country/vietnam"
            });
        }
        else if (upper.StartsWith("VN-HCM", StringComparison.OrdinalIgnoreCase))
        {
            rising.Insert(0, new RisingIndustryItemDto
            {
                Name = "Trung tâm Tài chính Quốc tế, Fintech & Thương mại Số TP.HCM",
                SectorCode = "ECONOMY",
                SharePct = 22.8,
                GrowthPct = 19.4,
                InflowConversionPct = 81.0,
                GrossMarginPct = 36.0,
                ReasonVi = $"{region.Name} giữ vai trò đầu tàu thanh toán số, logistics cảng Cát Lái-Cần Giờ và dịch vụ tài chính.",
                EvidenceUrl = "https://www.imf.org/en/Countries/VNM"
            });
        }
        else if (upper.StartsWith("VN-DN", StringComparison.OrdinalIgnoreCase))
        {
            rising.Insert(0, new RisingIndustryItemDto
            {
                Name = "Thiết kế Vi mạch Bán dẫn & Khu Thương mại Tự do Đà Nẵng",
                SectorCode = "SCIENCE",
                SharePct = 16.5,
                GrowthPct = 25.2,
                InflowConversionPct = 79.0,
                GrossMarginPct = 39.0,
                ReasonVi = "Chính sách đặc thù thu hút trung tâm thiết kế chip, cảng Liên Chiểu và du lịch MICE.",
                EvidenceUrl = "https://www.worldbank.org/en/country/vietnam"
            });
        }
        else if (upper.StartsWith("VN-HP", StringComparison.OrdinalIgnoreCase) || upper.StartsWith("VN-BN", StringComparison.OrdinalIgnoreCase) || upper.StartsWith("VN-BD", StringComparison.OrdinalIgnoreCase))
        {
            rising.Insert(0, new RisingIndustryItemDto
            {
                Name = $"Cụm Công nghiệp Công nghệ cao & Logistics Cảng ({region.Name})",
                SectorCode = "INDUSTRY",
                SharePct = 29.0,
                GrowthPct = 18.8,
                InflowConversionPct = 83.0,
                GrossMarginPct = 31.0,
                ReasonVi = $"Tâm điểm thu hút FDI điện tử, đóng gói chip và KCN sinh thái của Việt Nam.",
                EvidenceUrl = "https://www.worldbank.org/en/country/vietnam"
            });
        }
        else if (emerging.Count > 0)
        {
            emerging[0].ActionableOpportunityVi = $"Tại {region.Name}: {emerging[0].ActionableOpportunityVi}";
        }
    }

    private static List<SankeyConversionLinkDto> BuildSankeyLinks(
        List<MaturedIndustryItemDto> matured,
        List<DecliningIndustryItemDto> declining,
        List<RisingIndustryItemDto> rising,
        List<EmergingIndustryItemDto> emerging,
        double capitalShiftedUsdBn,
        List<IndustryTransition> transitions)
    {
        var links = new List<SankeyConversionLinkDto>();

        // 1. Luồng chuyển đổi Cột 1 (Đã lên / Thu hẹp) -> Cột 2 (Đang lên mạnh)
        for (int i = 0; i < Math.Min(4, matured.Count); i++)
        {
            var m = matured[i];
            var target = rising[i % rising.Count];
            double rate = m.OutflowConversionPct;
            double vol = Math.Round(Math.Max(1.2, capitalShiftedUsdBn * (0.14 - i * 0.018)), 1);
            links.Add(new SankeyConversionLinkDto
            {
                FromStage = "matured",
                FromName = m.Name,
                ToStage = "rising",
                ToName = target.Name,
                ConversionRatePct = rate,
                VolumeUsdBn = vol,
                ColorHex = SectorColorMap.GetValueOrDefault(target.SectorCode, "#10b981"),
                DriverVi = transitions.FirstOrDefault()?.Mechanism ?? $"Tái phân bổ vốn từ {m.Name} sang {target.Name} ({rate:0.#}%)."
            });
        }

        for (int i = 0; i < Math.Min(2, declining.Count); i++)
        {
            var d = declining[i];
            var target = rising[(i + 1) % rising.Count];
            double vol = Math.Round(Math.Max(0.9, capitalShiftedUsdBn * (0.11 - i * 0.02)), 1);
            links.Add(new SankeyConversionLinkDto
            {
                FromStage = "declining",
                FromName = d.Name,
                ToStage = "rising",
                ToName = target.Name,
                ConversionRatePct = d.AbsorptionRatePct,
                VolumeUsdBn = vol,
                ColorHex = "#f43f5e",
                DriverVi = $"Ngành {d.Name} thu hẹp, lực lượng & vốn hấp thụ vào {target.Name} ({d.AbsorptionRatePct:0.#}%)."
            });
        }

        // 2. Luồng chuyển đổi Cột 2 (Đang lên mạnh) -> Cột 3 (Có thể lên 2027–2036)
        for (int i = 0; i < Math.Min(5, emerging.Count); i++)
        {
            var r = rising[i % rising.Count];
            var e = emerging[i];
            double rate = Math.Round(Math.Clamp(e.BreakoutProbabilityPct * 0.86, 48.0, 88.0), 1);
            double vol = Math.Round(Math.Max(0.8, capitalShiftedUsdBn * (0.12 - i * 0.015)), 1);
            links.Add(new SankeyConversionLinkDto
            {
                FromStage = "rising",
                FromName = r.Name,
                ToStage = "emerging",
                ToName = e.Name,
                ConversionRatePct = rate,
                VolumeUsdBn = vol,
                ColorHex = SectorColorMap.GetValueOrDefault(e.SectorCode, "#a855f7"),
                DriverVi = e.ActionableOpportunityVi
            });
        }

        return links;
    }

    private static string EnsureHttpsUrl(string? url)
    {
        if (!string.IsNullOrWhiteSpace(url) &&
            Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
            uri.Scheme == Uri.UriSchemeHttps)
        {
            return uri.ToString();
        }
        return "https://www.worldbank.org/en/overview";
    }
}
