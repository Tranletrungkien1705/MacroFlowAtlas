using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Động cơ tính toán Chuyển dịch Cơ cấu Từng Năm (2026–2036) tất định cho Toàn cầu, 46 quốc gia,
/// 63 tỉnh/696 huyện/10.051 xã Việt Nam, các bang/KCN quốc tế và địa danh OSM live.
/// </summary>
public sealed class YearlyStructuralShiftService : IYearlyStructuralShiftService
{
    private static readonly string[] AllSectorCodes =
    {
        "SERVICES", "ECONOMY", "INDUSTRY", "SCIENCE", "TRANSPORT", "ENERGY", "CONSTRUCTION", "HEALTHCARE", "AGRICULTURE"
    };

    private static readonly Dictionary<string, (string Name, string Color)> SectorMeta = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SERVICES"] = ("Dịch vụ & Thương mại", "#38bdf8"),
        ["ECONOMY"] = ("Kinh tế & Tài chính", "#f59e0b"),
        ["INDUSTRY"] = ("Công nghiệp & Chế tạo", "#6366f1"),
        ["SCIENCE"] = ("Khoa học, AI & Bán dẫn", "#a855f7"),
        ["TRANSPORT"] = ("Vận tải & Logistics", "#06b6d4"),
        ["ENERGY"] = ("Năng lượng & Chuyển đổi xanh", "#eab308"),
        ["CONSTRUCTION"] = ("Xây dựng & Hạ tầng", "#fb923c"),
        ["HEALTHCARE"] = ("Y tế & Dược sinh học", "#f43f5e"),
        ["AGRICULTURE"] = ("Nông nghiệp & Thủy sản", "#22c55e")
    };

    private static readonly HashSet<string> AllowedScenarios = new(StringComparer.OrdinalIgnoreCase)
    {
        "baseline",
        "optimistic",
        "stress"
    };

    private readonly AppDbContext _db;
    private readonly AdminAtlasService _atlas;

    /// <summary>Khởi tạo YearlyStructuralShiftService.</summary>
    public YearlyStructuralShiftService(AppDbContext db, AdminAtlasService atlas)
    {
        _db = db;
        _atlas = atlas;
    }

    /// <summary>Kiểm tra tính hợp lệ của tham số kịch bản dự báo.</summary>
    public static bool IsValidScenario(string? scenario) =>
        string.IsNullOrWhiteSpace(scenario) || AllowedScenarios.Contains(scenario.Trim());

    /// <inheritdoc />
    public async Task<YearlyStructuralShiftResponseDto?> ComputeYearlyShiftAsync(
        string geoCode,
        int fromYear = 2026,
        int toYear = 2036,
        string scenario = "baseline",
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(geoCode)) return null;

        string cleanScenario = string.IsNullOrWhiteSpace(scenario)
            ? "baseline"
            : scenario.Trim().ToLowerInvariant();
        if (!AllowedScenarios.Contains(cleanScenario))
        {
            throw new ArgumentException($"Kịch bản '{scenario}' không hợp lệ. Chỉ chấp nhận: baseline, optimistic, stress.");
        }

        int safeFrom = Math.Clamp(fromYear, 2026, 2036);
        int safeTo = Math.Clamp(toYear, 2026, 2036);
        if (safeTo < safeFrom) (safeFrom, safeTo) = (safeTo, safeFrom);

        var resolved = await ResolveGeoTargetAsync(geoCode.Trim(), ct);
        if (resolved == null) return null;

        var baseMetrics = await LoadBaseline2026MetricsAsync(resolved, ct);
        var (baseShares, baseGrowths, baseTotalScale) = BuildAdjustedBaseline(resolved, baseMetrics);
        var precomputedWards = PrecomputeCandidateWards(resolved);

        var (growthMult, transitionSpeedMult, capitalMult, scenarioDesc) = cleanScenario switch
        {
            "optimistic" => (1.28, 1.32, 1.35, "Kịch bản Lạc quan: Dòng vốn FDI AI/Bán dẫn & chuyển đổi xanh tăng tốc mạnh, tự động hóa bứt phá."),
            "stress" => (0.68, 0.72, 0.74, "Kịch bản Rủi ro (Stress): Thắt chặt thanh khoản toàn cầu, phân mảnh chuỗi cung ứng & chi phí vốn neo cao."),
            _ => (1.0, 1.0, 1.0, "Kịch bản Cơ sở (Baseline): Xu hướng tái cấu trúc chuỗi cung ứng, AI và năng lượng sạch diễn ra theo quỹ đạo trung vị.")
        };

        // Tính toàn bộ 11 năm (2026..2036) để đảm bảo DeltaVsPrevYearPct luôn liền mạch ngay cả khi lọc [fromYear..toYear]
        var allYears = new List<YearlyShiftItemDto>(11);
        var prevShares = ComputeSyntheticPrevYearShares(baseShares, baseGrowths, transitionSpeedMult);
        var currentShares = new Dictionary<string, double>(baseShares, StringComparer.OrdinalIgnoreCase);
        double currentScale = baseTotalScale;

        for (int yr = 2026; yr <= 2036; yr++)
        {
            double stepProgress = (yr - 2026) / 10.0;
            var yearGrowths = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

            if (yr == 2026)
            {
                foreach (var sec in AllSectorCodes)
                {
                    yearGrowths[sec] = Math.Round(baseGrowths[sec] * growthMult, 2);
                }
                currentShares = NormalizeTo100(currentShares);
            }
            else
            {
                var nextRaw = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                foreach (var sec in AllSectorCodes)
                {
                    double g = ComputeYearSectorGrowth(
                        sec,
                        baseGrowths[sec],
                        resolved.DominantSector,
                        resolved.CountryCode,
                        yr,
                        growthMult,
                        transitionSpeedMult);

                    yearGrowths[sec] = g;
                    double factor = Math.Max(0.85, 1.0 + (g / 100.0) * (0.45 + 0.35 * transitionSpeedMult));
                    nextRaw[sec] = Math.Max(0.3, currentShares[sec] * factor);
                }

                currentShares = NormalizeTo100(nextRaw);
                double weightedAvgGrowth = AllSectorCodes.Sum(s => (currentShares[s] / 100.0) * yearGrowths[s]);
                currentScale = Math.Round(currentScale * Math.Max(0.95, 1.0 + weightedAvgGrowth / 100.0), 2);
            }

            var shareDtos = new List<YearlySectorShareDto>(AllSectorCodes.Length);
            foreach (var sec in AllSectorCodes)
            {
                double sh = currentShares[sec];
                double delta = Math.Round(sh - prevShares[sec], 2);
                var (sName, sColor) = SectorMeta[sec];
                double secGdp = Math.Round(Math.Max(0.01, currentScale * (sh / 100.0)), 2);

                shareDtos.Add(new YearlySectorShareDto
                {
                    SectorCode = sec,
                    SectorName = sName,
                    ColorHex = sColor,
                    SharePct = sh,
                    DeltaVsPrevYearPct = delta,
                    YoYGrowthPct = yearGrowths[sec],
                    GdpBillionUsd = secGdp
                });
            }

            shareDtos = shareDtos.OrderByDescending(x => x.SharePct).ToList();

            var topRising = shareDtos
                .OrderByDescending(x => x.DeltaVsPrevYearPct)
                .ThenByDescending(x => x.YoYGrowthPct)
                .First();

            var topDeclining = shareDtos
                .OrderBy(x => x.DeltaVsPrevYearPct)
                .ThenBy(x => x.YoYGrowthPct)
                .First();

            double capitalInflow = ComputeCapitalInflowForYear(resolved, currentScale, yr, stepProgress, capitalMult);
            double velocityScore = Math.Round(Math.Clamp(
                52.0 + topRising.YoYGrowthPct * 2.1 + stepProgress * 14.0 * transitionSpeedMult - (cleanScenario == "stress" ? 11.0 : 0.0),
                22.0,
                98.5), 1);

            double aiAutoPct = Math.Round(Math.Clamp(
                GetBaseAiAdoption(resolved.CountryCode, resolved.DominantSector) + (yr - 2026) * 3.8 * transitionSpeedMult,
                14.0,
                92.0), 1);

            double workforceShiftPct = Math.Round(Math.Clamp(
                (3.2 + Math.Abs(topRising.DeltaVsPrevYearPct) * 3.4 + (yr - 2026) * 0.25) * transitionSpeedMult,
                1.8,
                18.5), 1);

            var (orgFrom, orgTo) = BuildYearlyOrgShift(resolved, topRising.SectorCode, yr, aiAutoPct);
            var moneySummary = BuildYearlyMoneyFlowSummary(resolved, topRising, capitalInflow, yr, cleanScenario);
            var namedWards = SelectNamedWardDestinationsForYear(resolved, precomputedWards, topRising.SectorCode, capitalInflow, yr);
            var (catalyst, risk) = BuildYearCatalystAndRisk(resolved, topRising.SectorName, yr, cleanScenario);

            allYears.Add(new YearlyShiftItemDto
            {
                Year = yr,
                TotalGdpOrScaleUsdBn = Math.Round(currentScale, 2),
                CapitalInflowUsdBn = capitalInflow,
                MoneyFlowVelocityScore = velocityScore,
                MoneyFlowSummary = moneySummary,
                TopRisingSectorCode = topRising.SectorCode,
                TopRisingSectorName = topRising.SectorName,
                TopRisingDeltaPct = topRising.DeltaVsPrevYearPct,
                TopRisingGrowthPct = topRising.YoYGrowthPct,
                TopDecliningSectorCode = topDeclining.SectorCode,
                TopDecliningSectorName = topDeclining.SectorName,
                TopDecliningDeltaPct = topDeclining.DeltaVsPrevYearPct,
                SectorShares = shareDtos,
                OrgRestructuringFrom = orgFrom,
                OrgRestructuringTo = orgTo,
                WorkforceShiftPct = workforceShiftPct,
                AiAutomationPct = aiAutoPct,
                NamedWardDestinations = namedWards,
                YearCatalyst = catalyst,
                YearRisk = risk
            });

            prevShares = new Dictionary<string, double>(currentShares, StringComparer.OrdinalIgnoreCase);
        }

        var filteredYears = allYears
            .Where(y => y.Year >= safeFrom && y.Year <= safeTo)
            .ToList();

        return new YearlyStructuralShiftResponseDto
        {
            GeoCode = resolved.Code,
            GeoName = resolved.Name,
            AdminPath = resolved.AdminPath,
            CountryCode = resolved.CountryCode,
            Level = resolved.Level,
            Scenario = cleanScenario,
            ScenarioDescription = scenarioDesc,
            FromYear = safeFrom,
            ToYear = safeTo,
            DominantSector = resolved.DominantSector,
            LocalClusterTag = resolved.LocalClusterTag,
            Lat = resolved.Lat,
            Lng = resolved.Lng,
            Years = filteredYears
        };
    }

    private async Task<ResolvedTarget?> ResolveGeoTargetAsync(string rawCode, CancellationToken ct)
    {
        var atlasUnit = _atlas.ResolveUnit(rawCode);
        var dbNode = await _db.GeoNodes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code.ToUpper() == rawCode.ToUpperInvariant(), ct);

        if (atlasUnit == null && dbNode == null)
        {
            return null;
        }

        if (dbNode != null && dbNode.Code.Equals("WORLD", StringComparison.OrdinalIgnoreCase))
        {
            return new ResolvedTarget(
                "WORLD",
                "Toàn cầu",
                "Toàn cầu (46 nền kinh tế & mạng lưới hành lang)",
                "WORLD",
                -1,
                "SCIENCE",
                "Chuyển dịch AI, Bán dẫn, Năng lượng sạch & Tái định vị Chuỗi cung ứng Toàn cầu",
                dbNode.Lat,
                dbNode.Lng,
                atlasUnit,
                dbNode);
        }

        if (dbNode != null && dbNode.Level == 0)
        {
            return new ResolvedTarget(
                dbNode.Code,
                dbNode.Name,
                $"Toàn cầu › {dbNode.Name}",
                dbNode.Code,
                0,
                "INDUSTRY",
                dbNode.Summary,
                dbNode.Lat,
                dbNode.Lng,
                atlasUnit,
                dbNode);
        }

        if (atlasUnit != null)
        {
            string domSec = !string.IsNullOrWhiteSpace(atlasUnit.DominantSector)
                ? atlasUnit.DominantSector
                : "INDUSTRY";
            string tag = !string.IsNullOrWhiteSpace(atlasUnit.TagOrZone)
                ? atlasUnit.TagOrZone
                : $"{atlasUnit.Name} · Cụm kinh tế địa phương ({atlasUnit.CountryName})";

            return new ResolvedTarget(
                atlasUnit.Code,
                atlasUnit.Name,
                atlasUnit.AdminPath,
                atlasUnit.CountryCode,
                atlasUnit.Level,
                domSec,
                tag,
                atlasUnit.Lat,
                atlasUnit.Lng,
                atlasUnit,
                dbNode);
        }

        // Trường hợp nút cấp 3/4 của MacroSeeder chưa có alias trực tiếp trong atlasUnit
        string guessedCountry = dbNode!.Code.Contains('-')
            ? dbNode.Code.Split('-')[0].ToUpperInvariant()
            : dbNode.Code.ToUpperInvariant();
        string inferredSec = InferSectorFromText(dbNode.Summary);

        return new ResolvedTarget(
            dbNode.Code,
            dbNode.Name,
            dbNode.Name,
            guessedCountry,
            dbNode.Level,
            inferredSec,
            dbNode.Summary,
            dbNode.Lat,
            dbNode.Lng,
            null,
            dbNode);
    }

    private async Task<List<SectorAnnualMetric>> LoadBaseline2026MetricsAsync(ResolvedTarget target, CancellationToken ct)
    {
        var candidates = new List<string> { target.Code };
        if (target.AtlasUnit?.ProvinceCode != null) candidates.Add(target.AtlasUnit.ProvinceCode);
        if (!string.IsNullOrWhiteSpace(target.CountryCode)) candidates.Add(target.CountryCode);
        if (!string.IsNullOrWhiteSpace(target.DbNode?.ParentCode)) candidates.Add(target.DbNode.ParentCode);
        candidates.Add("WORLD");

        var orderedCands = candidates
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Tải toàn bộ ứng viên trong 1 truy vấn SQL duy nhất thay vì vòng lặp N+1 round-trip
        var allCandidateRows = await _db.SectorAnnualMetrics.AsNoTracking()
            .Where(x => orderedCands.Contains(x.GeoCode.ToUpper()) && !x.IsForecast && x.Year <= 2026)
            .ToListAsync(ct);

        if (allCandidateRows.Count == 0)
        {
            return new List<SectorAnnualMetric>();
        }

        var byGeo = allCandidateRows
            .GroupBy(x => x.GeoCode.ToUpperInvariant(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        foreach (var cand in orderedCands)
        {
            if (!byGeo.TryGetValue(cand, out var candRows) || candRows.Count == 0)
                continue;

            var rows2026 = candRows.Where(x => x.Year == 2026).ToList();
            if (rows2026.Count >= 6) return rows2026;

            int latestYr = candRows.Max(x => x.Year);
            var latestRows = candRows.Where(x => x.Year == latestYr).ToList();
            if (latestRows.Count >= 6) return latestRows;
        }

        return new List<SectorAnnualMetric>();
    }

    private static (Dictionary<string, double> Shares, Dictionary<string, double> Growths, double TotalScale) BuildAdjustedBaseline(
        ResolvedTarget target,
        List<SectorAnnualMetric> metrics)
    {
        var rawShares = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var growths = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        double metricSumGdp = metrics.Sum(m => Math.Max(0.01, m.GdpBillionUsd));
        var metricMap = metrics.ToDictionary(m => m.SectorCode, StringComparer.OrdinalIgnoreCase);

        foreach (var sec in AllSectorCodes)
        {
            if (metricMap.TryGetValue(sec, out var m))
            {
                rawShares[sec] = metricSumGdp > 0 ? (m.GdpBillionUsd / metricSumGdp) * 100.0 : 11.1;
                growths[sec] = Math.Clamp(m.GrowthRatePct, -2.0, 22.0);
            }
            else
            {
                rawShares[sec] = 11.1;
                growths[sec] = 4.5;
            }
        }

        // Điều chỉnh chuyên môn hóa địa phương cho Tỉnh/Bang (Level 2), Quận/Huyện (Level 3), Xã/Phường/KCN (Level 4)
        if (target.Level >= 2)
        {
            double boostWeight = target.Level switch
            {
                2 => 1.18,
                3 => 1.28,
                _ => !string.IsNullOrWhiteSpace(target.AtlasUnit?.TagOrZone) ? 1.48 : 1.32
            };

            string dom = target.DominantSector;
            if (rawShares.ContainsKey(dom))
            {
                rawShares[dom] *= boostWeight;
                growths[dom] = Math.Round(Math.Clamp(growths[dom] + (target.Level == 4 ? 2.4 : 1.4), -1.0, 24.0), 2);
            }

            // Cộng hưởng liên ngành đặc thù địa bàn
            switch (dom)
            {
                case "SCIENCE":
                    rawShares["INDUSTRY"] *= 1.16;
                    growths["SCIENCE"] = Math.Round(Math.Max(growths["SCIENCE"], 11.2), 2);
                    growths["SERVICES"] = Math.Round(growths["SERVICES"] + 1.1, 2);
                    break;
                case "ECONOMY":
                    rawShares["SERVICES"] *= 1.20;
                    growths["ECONOMY"] = Math.Round(Math.Max(growths["ECONOMY"], 8.4), 2);
                    break;
                case "ENERGY":
                    rawShares["CONSTRUCTION"] *= 1.12;
                    growths["ENERGY"] = Math.Round(Math.Max(growths["ENERGY"], 9.2), 2);
                    break;
                case "CONSTRUCTION":
                    rawShares["SERVICES"] *= 1.14;
                    rawShares["INDUSTRY"] *= 1.12;
                    growths["CONSTRUCTION"] = Math.Round(Math.Max(growths["CONSTRUCTION"], 8.8), 2);
                    break;
                case "TRANSPORT":
                    rawShares["SERVICES"] *= 1.15;
                    growths["TRANSPORT"] = Math.Round(Math.Max(growths["TRANSPORT"], 9.4), 2);
                    break;
                case "AGRICULTURE":
                    rawShares["SERVICES"] *= 1.08;
                    growths["AGRICULTURE"] = Math.Round(Math.Max(growths["AGRICULTURE"], 4.6), 2);
                    break;
            }
        }

        // Đảm bảo mức nền tổng quy mô kinh tế hợp lý theo cấp hành chính
        double totalScale = metricSumGdp > 1.0 ? metricSumGdp : 500.0;
        if (target.Level == 2)
        {
            double unitCap = target.AtlasUnit?.EstimatedCapitalUsdBn ?? 12.0;
            totalScale = Math.Max(8.5, Math.Min(totalScale * 0.35, unitCap * 5.2));
        }
        else if (target.Level == 3)
        {
            double unitCap = target.AtlasUnit?.EstimatedCapitalUsdBn ?? 3.5;
            totalScale = Math.Max(2.2, unitCap * 3.8);
        }
        else if (target.Level >= 4)
        {
            double unitCap = target.AtlasUnit?.EstimatedCapitalUsdBn ?? 1.2;
            totalScale = Math.Max(0.45, unitCap * 2.6);
        }

        return (NormalizeTo100(rawShares), growths, Math.Round(totalScale, 2));
    }

    private static Dictionary<string, double> ComputeSyntheticPrevYearShares(
        Dictionary<string, double> shares2026,
        Dictionary<string, double> growths2026,
        double transitionSpeedMult)
    {
        var prevRaw = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var sec in AllSectorCodes)
        {
            double g = growths2026[sec];
            double factor = Math.Max(0.85, 1.0 + (g / 100.0) * 0.45 * transitionSpeedMult);
            prevRaw[sec] = Math.Max(0.3, shares2026[sec] / factor);
        }
        return NormalizeTo100(prevRaw);
    }

    private static double ComputeYearSectorGrowth(
        string sectorCode,
        double baseGrowth,
        string dominantSector,
        string countryCode,
        int year,
        double growthMult,
        double transitionSpeedMult)
    {
        int t = year - 2026;
        double structuralTrend = sectorCode switch
        {
            "SCIENCE" => 2.2 + 0.25 * t,
            "ENERGY" => 1.8 + 0.22 * t,
            "TRANSPORT" => 1.6 + 0.16 * t,
            "SERVICES" => 0.9 + 0.08 * t,
            "HEALTHCARE" => 1.2 + 0.14 * t,
            "ECONOMY" => 0.7 + 0.06 * t,
            "CONSTRUCTION" => 0.4 - 0.05 * t,
            "INDUSTRY" => 0.3 - 0.04 * t,
            "AGRICULTURE" => -0.8 - 0.08 * t,
            _ => 0.0
        };

        if (sectorCode.Equals(dominantSector, StringComparison.OrdinalIgnoreCase))
        {
            structuralTrend += 1.1;
        }

        if (countryCode is "VN" or "IN" or "ID" or "MY" or "MX" && sectorCode is "INDUSTRY" or "CONSTRUCTION" or "TRANSPORT")
        {
            structuralTrend += 0.9;
        }

        // Sóng chu kỳ nhẹ theo năm để mỗi năm trong giai đoạn 2026-2036 có nhịp điệu riêng thực tế
        double cycleWave = Math.Sin((year - 2026) * 0.75 + sectorCode.Length) * 0.45;
        double raw = (baseGrowth + structuralTrend * transitionSpeedMult * 0.55 + cycleWave) * growthMult;
        return Math.Round(Math.Clamp(raw, -3.5, 26.5), 2);
    }

    private static Dictionary<string, double> NormalizeTo100(Dictionary<string, double> raw)
    {
        double sum = raw.Values.Sum();
        if (sum <= 1e-9 || double.IsNaN(sum) || double.IsInfinity(sum))
        {
            sum = AllSectorCodes.Length * 12.5;
        }

        var res = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        string maxKey = AllSectorCodes[0];
        double maxVal = double.MinValue;
        double roundedSum = 0;

        foreach (var sec in AllSectorCodes)
        {
            double v = raw.TryGetValue(sec, out var val) && !double.IsNaN(val) && !double.IsInfinity(val)
                ? Math.Max(0.1, val)
                : 11.1;
            double pct = Math.Round((v / sum) * 100.0, 2);
            res[sec] = pct;
            roundedSum += pct;
            if (pct > maxVal)
            {
                maxVal = pct;
                maxKey = sec;
            }
        }

        double diff = Math.Round(100.0 - roundedSum, 2);
        res[maxKey] = Math.Round(res[maxKey] + diff, 2);
        return res;
    }

    private static double ComputeCapitalInflowForYear(
        ResolvedTarget target,
        double scaleAtYear,
        int year,
        double stepProgress,
        double capitalMult)
    {
        double baseRatio = target.Level switch
        {
            -1 or 0 => 0.028,
            1 => 0.045,
            2 => 0.14,
            3 => 0.22,
            _ => 0.34
        };
        double wave = 1.0 + stepProgress * 0.32 + Math.Sin((year - 2026) * 0.9) * 0.05;
        double val = scaleAtYear * baseRatio * wave * capitalMult;
        return Math.Round(Math.Max(0.12, val), 2);
    }

    private static double GetBaseAiAdoption(string countryCode, string dominantSector)
    {
        double countryBase = countryCode switch
        {
            "US" or "SG" or "IL" or "KR" or "TW" => 44.0,
            "CN" or "JP" or "DE" or "GB" or "FR" or "NL" or "CH" or "SE" or "CA" or "AE" => 38.0,
            "VN" or "IN" or "MY" or "TH" or "PL" or "RU" or "AU" or "SA" or "MX" => 29.0,
            _ => 22.0
        };
        if (dominantSector is "SCIENCE" or "ECONOMY") countryBase += 7.0;
        return countryBase;
    }

    private static (string From, string To) BuildYearlyOrgShift(
        ResolvedTarget target,
        string topRisingSector,
        int year,
        double aiAutoPct)
    {
        string loc = target.Name;
        if (year <= 2028)
        {
            return topRisingSector switch
            {
                "SCIENCE" => (
                    $"Mô hình gia công phần mềm / lắp ráp OEM phụ thuộc nhân công giá rẻ tại {loc}",
                    $"Tổ hợp thiết kế vi mạch, Trung tâm R&D AI & Dây chuyền tự động hóa (AI {aiAutoPct}%)"
                ),
                "ENERGY" => (
                    $"Doanh nghiệp vận hành nhiên liệu hóa thạch & lưới điện phân mảnh tại {loc}",
                    $"Liên doanh điện tái tạo + pin lưu trữ BESS & giao dịch chứng chỉ xanh (AI {aiAutoPct}%)"
                ),
                "ECONOMY" => (
                    $"Ngân hàng chi nhánh vật lý & cấp tín dụng thủ công tại {loc}",
                    $"Ngân hàng lõi đám mây, Open Banking Fintech & thẩm định dòng tiền bằng AI ({aiAutoPct}%)"
                ),
                "TRANSPORT" => (
                    $"Vận tải truyền thống phân mảnh, tàu nhiên liệu hóa thạch & kho thủ công tại {loc}",
                    $"Logistics đa phương thức 4PL, tàu methanol xanh, cảng tự động & quản trị vận tải bằng AI ({aiAutoPct}%)"
                ),
                _ => (
                    $"Sản xuất quy mô nhỏ phân mảnh & logistics thủ công tại {loc}",
                    $"KCN sinh thái chuẩn ESG, kho lạnh tự động & ERP chuỗi cung ứng số ({aiAutoPct}%)"
                )
            };
        }

        if (year <= 2032)
        {
            return (
                $"Doanh nghiệp đơn ngành phụ thuộc nhập khẩu linh kiện & vận hành bán tự động tại {loc}",
                $"Cụm công nghiệp tích hợp dọc ODM + Robot cộng tác Cobot & Trung tâm dữ liệu vùng (AI {aiAutoPct}%)"
            );
        }

        return (
            $"Cấu trúc quản trị phân tầng truyền thống & chuỗi cung ứng phát thải cao tại {loc}",
            $"Doanh nghiệp tự trị AI-Native, sản xuất Net-Zero & điều phối vốn xuyên biên giới tức thời ({aiAutoPct}%)"
        );
    }

    private static string BuildYearlyMoneyFlowSummary(
        ResolvedTarget target,
        YearlySectorShareDto topRising,
        double capitalUsdBn,
        int year,
        string scenario)
    {
        string prefix = scenario == "optimistic"
            ? "Sóng vốn tăng tốc"
            : scenario == "stress"
                ? "Dòng vốn chọn lọc phòng thủ"
                : "Luồng vốn tái cấu trúc";

        string channel = topRising.SectorCode switch
        {
            "SCIENCE" => "FDI công nghệ cao & Quỹ VC/PE bán dẫn–AI",
            "ECONOMY" => "Thanh khoản liên ngân hàng số, ETF & Trái phiếu xanh",
            "ENERGY" => "Tín dụng dự án JETP, PPA điện sạch & Hợp đồng hydro",
            "CONSTRUCTION" => "Vốn PPP hạ tầng chiến lược & Trái phiếu đô thị",
            "TRANSPORT" => "Vốn đội tàu xanh IMO, hạ tầng cảng tự động & chuỗi cung ứng 4PL xuyên biên giới",
            "HEALTHCARE" => "Vốn R&D dược sinh học & Bảo hiểm y tế số",
            _ => "FDI sản xuất chuỗi cung ứng cấp 1 & Tín dụng thương mại L/C"
        };

        return $"{prefix} năm {year}: ~${capitalUsdBn:0.##}B chảy vào {target.Name} qua kênh {channel}, kéo tỷ trọng {topRising.SectorName} tăng {topRising.DeltaVsPrevYearPct:+0.##;-0.##;0}% lên {topRising.SharePct}%.";
    }

    private PrecomputedWardPool PrecomputeCandidateWards(ResolvedTarget target)
    {
        if (target.Level == 4 && target.AtlasUnit != null)
        {
            var u = target.AtlasUnit;
            var siblings = !string.IsNullOrWhiteSpace(u.ProvinceCode)
                ? _atlas.GetDistricts(u.ProvinceCode)
                    .SelectMany(d => _atlas.GetWards(d.Code))
                    .Where(s => !s.Code.Equals(u.Code, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(s => !string.IsNullOrWhiteSpace(s.TagOrZone))
                    .ThenByDescending(s => s.EstimatedCapitalUsdBn ?? 0)
                    .Take(2)
                    .ToList()
                : new List<AdminUnitDto>();
            return new PrecomputedWardPool(siblings, new Dictionary<string, List<AdminUnitDto>>(StringComparer.OrdinalIgnoreCase));
        }

        var candidateWards = GatherCandidateWards(target);
        if (candidateWards.Count == 0)
        {
            return new PrecomputedWardPool(candidateWards, new Dictionary<string, List<AdminUnitDto>>(StringComparer.OrdinalIgnoreCase));
        }

        // Sắp xếp 1 lần theo điểm nền (TagOrZone + Capital), sau đó lọc top theo từng ngành khi vào vòng lặp 11 năm
        var baseSorted = candidateWards
            .OrderByDescending(w => (!string.IsNullOrWhiteSpace(w.TagOrZone) ? 25.0 : 0.0) + (w.EstimatedCapitalUsdBn ?? 0.5) * 1.4)
            .ToList();

        var topBySector = new Dictionary<string, List<AdminUnitDto>>(StringComparer.OrdinalIgnoreCase);
        foreach (var sec in AllSectorCodes)
        {
            var matched = new List<AdminUnitDto>(6);
            foreach (var w in baseSorted)
            {
                if (string.Equals(w.DominantSector, sec, StringComparison.OrdinalIgnoreCase))
                {
                    matched.Add(w);
                    if (matched.Count >= 6) break;
                }
            }

            if (matched.Count < 6)
            {
                foreach (var w in baseSorted)
                {
                    if (!string.Equals(w.DominantSector, sec, StringComparison.OrdinalIgnoreCase))
                    {
                        matched.Add(w);
                        if (matched.Count >= 6) break;
                    }
                }
            }

            topBySector[sec] = matched
                .OrderByDescending(w =>
                {
                    double s = !string.IsNullOrWhiteSpace(w.TagOrZone) ? 25.0 : 0.0;
                    if (string.Equals(w.DominantSector, sec, StringComparison.OrdinalIgnoreCase)) s += 20.0;
                    s += (w.EstimatedCapitalUsdBn ?? 0.5) * 1.4;
                    return s;
                })
                .Take(6)
                .ToList();
        }

        return new PrecomputedWardPool(baseSorted, topBySector);
    }

    private sealed record PrecomputedWardPool(
        List<AdminUnitDto> Candidates,
        Dictionary<string, List<AdminUnitDto>> TopBySector);

    private List<NamedWardCapitalTargetDto> SelectNamedWardDestinationsForYear(
        ResolvedTarget target,
        PrecomputedWardPool precomputed,
        string topRisingSector,
        double totalCapital,
        int year)
    {
        var result = new List<NamedWardCapitalTargetDto>();

        if (target.Level == 4 && target.AtlasUnit != null)
        {
            var u = target.AtlasUnit;
            result.Add(new NamedWardCapitalTargetDto
            {
                AdminCode = u.Code,
                AdminPath = u.AdminPath,
                ProvinceName = u.ProvinceName ?? u.CountryName,
                DistrictName = u.DistrictName ?? u.Name,
                WardName = u.Name,
                CapitalUsdBn = Math.Round(totalCapital * 0.62, 2),
                FocusSector = topRisingSector,
                AnchorDriver = !string.IsNullOrWhiteSpace(u.TagOrZone)
                    ? $"{u.TagOrZone} (Giai đoạn {year})"
                    : $"Cụm tăng trưởng {SectorMeta[topRisingSector].Name} tại {u.Name} ({year})",
                Lat = u.Lat,
                Lng = u.Lng
            });

            foreach (var sib in precomputed.Candidates)
            {
                result.Add(new NamedWardCapitalTargetDto
                {
                    AdminCode = sib.Code,
                    AdminPath = sib.AdminPath,
                    ProvinceName = sib.ProvinceName ?? u.CountryName,
                    DistrictName = sib.DistrictName ?? sib.Name,
                    WardName = sib.Name,
                    CapitalUsdBn = Math.Round(totalCapital * 0.19, 2),
                    FocusSector = sib.DominantSector ?? topRisingSector,
                    AnchorDriver = sib.TagOrZone ?? $"Vệ tinh lan tỏa chuỗi cung ứng {sib.DistrictName}",
                    Lat = sib.Lat,
                    Lng = sib.Lng
                });
            }

            return result;
        }

        var candidateWards = precomputed.Candidates;
        if (candidateWards.Count == 0)
        {
            // Trường hợp địa danh live OSM cấp 4 không có con trong atlas nội bộ
            result.Add(new NamedWardCapitalTargetDto
            {
                AdminCode = target.Code,
                AdminPath = target.AdminPath,
                ProvinceName = target.AtlasUnit?.ProvinceName ?? target.Name,
                DistrictName = target.AtlasUnit?.DistrictName ?? target.Name,
                WardName = target.Name,
                CapitalUsdBn = Math.Round(totalCapital, 2),
                FocusSector = topRisingSector,
                AnchorDriver = target.LocalClusterTag,
                Lat = target.Lat,
                Lng = target.Lng
            });
            return result;
        }

        int yearOffset = (year - 2026) % Math.Max(1, Math.Min(4, candidateWards.Count));
        var ranked = precomputed.TopBySector.TryGetValue(topRisingSector, out var preRanked)
            ? preRanked
            : candidateWards.Take(6).ToList();

        // Xoay nhẹ thứ tự top 3 theo năm để thể hiện các dự án giải ngân theo từng giai đoạn 2026..2036
        var picked = new List<AdminUnitDto>();
        for (int i = 0; i < Math.Min(3, ranked.Count); i++)
        {
            picked.Add(ranked[(i + yearOffset) % ranked.Count]);
        }

        double[] weights = { 0.46, 0.32, 0.22 };
        for (int i = 0; i < picked.Count; i++)
        {
            var w = picked[i];
            result.Add(new NamedWardCapitalTargetDto
            {
                AdminCode = w.Code,
                AdminPath = w.AdminPath,
                ProvinceName = w.ProvinceName ?? w.CountryName,
                DistrictName = w.DistrictName ?? w.Name,
                WardName = w.Name,
                CapitalUsdBn = Math.Round(totalCapital * weights[i], 2),
                FocusSector = w.DominantSector ?? topRisingSector,
                AnchorDriver = !string.IsNullOrWhiteSpace(w.TagOrZone)
                    ? w.TagOrZone
                    : $"Khu phát triển {SectorMeta[topRisingSector].Name} ({w.DistrictName})",
                Lat = w.Lat,
                Lng = w.Lng
            });
        }

        return result;
    }

    private List<AdminUnitDto> GatherCandidateWards(ResolvedTarget target)
    {
        if (target.Level == 3)
        {
            return _atlas.GetWards(target.Code);
        }
        if (target.Level == 2)
        {
            return _atlas.GetDistricts(target.Code)
                .SelectMany(d => _atlas.GetWards(d.Code))
                .ToList();
        }
        if (target.Level == 1)
        {
            return _atlas.GetProvinces(target.Code)
                .SelectMany(p => _atlas.GetDistricts(p.Code))
                .SelectMany(d => _atlas.GetWards(d.Code))
                .ToList();
        }

        // WORLD hoặc REG-*
        var anchorCountries = target.Code switch
        {
            "REG-NA" => new[] { "US", "CA", "MX" },
            "REG-EA" => new[] { "CN", "JP", "KR", "TW" },
            "REG-EU" => new[] { "DE", "NL", "GB", "FR" },
            "REG-SEA" => new[] { "VN", "SG", "ID", "MY" },
            "REG-SAME" => new[] { "IN", "SA", "AE", "IL" },
            "REG-LAF" => new[] { "BR", "CL", "ZA", "NG" },
            "REG-EURASIA" => new[] { "RU", "KZ", "TR", "UA" },
            _ => new[] { "US", "VN", "CN", "TW", "DE", "SG", "JP", "IN", "AE" }
        };

        return anchorCountries
            .SelectMany(c => _atlas.GetProvinces(c))
            .SelectMany(p => _atlas.GetDistricts(p.Code))
            .SelectMany(d => _atlas.GetWards(d.Code))
            .Where(w => !string.IsNullOrWhiteSpace(w.TagOrZone))
            .ToList();
    }

    private static (string Catalyst, string Risk) BuildYearCatalystAndRisk(
        ResolvedTarget target,
        string topRisingSectorName,
        int year,
        string scenario)
    {
        string regionBucket = target.CountryCode switch
        {
            "VN" => "VN",
            "US" => "US",
            "CN" => "CN",
            "RU" => "RU",
            "DE" or "GB" or "FR" or "NL" or "IT" or "ES" or "CH" or "SE" or "NO" or "PL" or "UA" => "EU",
            "JP" or "KR" or "TW" => "EA",
            "IN" => "IN",
            "SG" or "TH" or "ID" or "MY" or "PH" => "ASEAN",
            "SA" or "AE" or "QA" or "IL" or "TR" => "ME",
            "MX" or "BR" or "AR" or "CL" or "CO" => "LATAM",
            "WORLD" => "WORLD",
            _ => "GLOBAL"
        };

        string catalyst = (regionBucket, year) switch
        {
            ("VN", 2026) => $"Vận hành thương mại Sân bay Long Thành giai đoạn 1 & mở rộng cụm đóng gói bán dẫn tại {target.Name}.",
            ("VN", 2027) => $"Khởi thông cụm cảng trung chuyển Cái Mép–Lạch Huyện số hóa & bứt tốc {topRisingSectorName} tại {target.Name}.",
            ("VN", 2028) => $"Trung tâm Tài chính Quốc tế TP.HCM/Đà Nẵng vận hành đầy đủ khung thử nghiệm Fintech & tín dụng xanh tới {target.Name}.",
            ("VN", 2029) => $"Chuỗi cung ứng điện tử – xe điện ASEAN nâng tỷ lệ nội địa hóa cấp 1 lên >50% tại {target.Name}.",
            ("VN", 2030) => $"Cột mốc Net-Zero công nghiệp giai đoạn 1: điện gió ngoài khơi & DPPA cấp điện sạch cho các KCN ở {target.Name}.",
            ("VN", 2031) => $"Đầu tư mạnh vào tuyến đường sắt tốc độ cao Bắc–Nam & logistics lạnh xuyên biên giới qua {target.Name}.",
            ("VN", 2032) => $"Nâng cấp từ đóng gói ATP lên thiết kế IP & sản xuất vật liệu bán dẫn phụ trợ tại {target.Name}.",
            ("VN", 2033) => $"Tỷ trọng kinh tế số vượt 32% GDP thúc đẩy tự động hóa nhà máy thông minh tại {target.Name}.",
            ("VN", 2034) => $"Hệ sinh thái doanh nghiệp công nghệ nội địa đạt chuẩn ODM xuất khẩu dịch vụ AI/Cloud từ {target.Name}.",
            ("VN", 2035) => $"Thế hệ hạ tầng cảng – đường sắt – lưới điện thông minh hoàn chỉnh giúp {target.Name} giảm 22% chi phí logistics.",
            ("VN", 2036) => $"Chu kỳ 10 năm hoàn tất: {target.Name} định vị mắt xích công nghệ cao & dịch vụ giá trị gia tăng của châu Á.",

            ("US", 2026) => $"Giải ngân cao điểm Đạo luật CHIPS & IRA đưa hàng loạt Fab bán dẫn và trung tâm dữ liệu AI vào vận hành tại {target.Name}.",
            ("US", 2027) => $"Mở rộng lưới truyền tải siêu cao áp & điện hạt nhân nhỏ SMR cấp điện cho cụm AI hyperscale ở {target.Name}.",
            ("US", 2028) => $"Tự động hóa robot hình người và AI tác tử (Agentic AI) nâng mạnh năng suất lao động tại {target.Name}.",
            ("US", 2029) => $"Chuỗi cung ứng nearshoring Bắc Mỹ hoàn thiện vòng khép kín phần cứng – phần mềm quanh {target.Name}.",
            ("US", 2030) => $"Thương mại hóa chip tiến trình <1.4nm và pin thể rắn quy mô công nghiệp tại {target.Name}.",
            ("US", 2031) => $"Y học chính xác & liệu pháp gen AI tạo bứt phá biên lợi nhuận nhóm {topRisingSectorName} tại {target.Name}.",
            ("US", 2032) => $"Chuẩn hóa thanh toán tài sản số tổ chức & hạ tầng điện toán lượng tử thương mại ở {target.Name}.",
            ("US", 2033) => $"Đầu tư tái tạo lưới điện & công nghiệp không gian quỹ đạo thấp mở rộng doanh thu dịch vụ tại {target.Name}.",
            ("US", 2034) => $"Thế hệ nhà máy tự trị 100% kết nối mô hình AI công nghiệp tạo chu kỳ tăng trưởng mới tại {target.Name}.",
            ("US", 2035) => $"Nền kinh tế khử carbon công nghiệp đạt quy mô xuất khẩu công nghệ sạch toàn cầu từ {target.Name}.",
            ("US", 2036) => $"Hoàn tất thập kỷ chuyển dịch: AI, bán dẫn & sinh học chiếm tỷ trọng áp đảo tại {target.Name}.",

            ("CN", 2026) => $"Chiến lược 'Lực lượng sản xuất chất lượng mới' đẩy mạnh xe điện, pin thể rắn & AI nội địa tại {target.Name}.",
            ("CN", 2027) => $"Tự chủ thiết bị quang khắc DUV/bán dẫn công suất & mở rộng xuất khẩu công nghệ sang ASEAN/LATAM từ {target.Name}.",
            ("CN", 2028) => $"Bùng nổ robot công nghiệp mật độ cao & nhà máy tối (dark factories) nâng cấp chuỗi {topRisingSectorName} tại {target.Name}.",
            ("CN", 2029) => $"Quốc tế hóa thanh toán CIPS & hành lang thương mại xanh sang Trung Đông – Nam Mỹ qua {target.Name}.",
            ("CN", 2030) => $"Đạt đỉnh phát thải CO2 theo lộ trình 2030: siêu lưới UHV kết hợp điện mặt trời – lưu trữ BESS tại {target.Name}.",
            ("CN", 2031) => $"Kinh tế tầm thấp (eVTOL/drone logistics) & hàng không dân dụng C919 mở rộng thị phần tại {target.Name}.",
            ("CN", 2032) => $"Chuyển dịch mạnh từ xuất khẩu hàng giá rẻ sang giải pháp hạ tầng số, năng lượng và tự động hóa tại {target.Name}.",
            ("CN", 2033) => $"Tái cân bằng tiêu dùng dịch vụ y tế người cao tuổi & công nghệ sinh học tăng tốc ở {target.Name}.",
            ("CN", 2034) => $"Tích hợp AI mô hình lớn vào toàn bộ chuỗi thiết kế công nghiệp & logistics cảng biển tại {target.Name}.",
            ("CN", 2035) => $"Thế hệ lưới điện thông minh 100% tái tạo – hạt nhân cung ứng điện giá rẻ cho cụm {target.Name}.",
            ("CN", 2036) => $"Hoàn tất chuyển đổi cấu trúc sang nền kinh tế công nghệ sâu, tự động hóa & dịch vụ cao cấp tại {target.Name}.",

            ("RU", 2026) => $"Đẩy mạnh thay thế nhập khẩu công nghệ chủ quyền, chuyển trục LNG/năng lượng sang Đông Á & Ấn Độ từ {target.Name}.",
            ("RU", 2027) => $"Mở rộng tuyến hàng hải Biển Bắc (NSR) quanh năm cùng đội tàu phá băng hạt nhân kết nối {target.Name}.",
            ("RU", 2028) => $"Tăng tốc tự động hóa robot công nghiệp & hóa dầu giá trị cao thay xuất khẩu thô tại {target.Name}.",
            ("RU", 2029) => $"Hoàn thiện hệ thống thanh toán thương mại đa phương Á–Âu & công nghiệp phần mềm chủ quyền ở {target.Name}.",
            ("RU", 2030) => $"Các dự án Arctic LNG & tổ hợp hóa dầu polymer bước vào công suất ổn định thúc đẩy {target.Name}.",
            ("RU", 2031) => $"Nông nghiệp chính xác & phân bón xanh mở rộng thị phần an ninh lương thực toàn cầu qua {target.Name}.",
            ("RU", 2032) => $"Phát triển lò phản ứng hạt nhân mô-đun nhỏ & thiết bị điện lực xuất khẩu sang đối tác tại {target.Name}.",
            ("RU", 2033) => $"Hành lang đường sắt Bắc–Nam (INSTC) rút ngắn thời gian vận tải hàng hóa Á–Âu qua {target.Name}.",
            ("RU", 2034) => $"Tăng tỷ trọng chế tạo máy, vật liệu composite và dịch vụ tính toán AI chi phí điện thấp tại {target.Name}.",
            ("RU", 2035) => $"Chuỗi công nghiệp nội địa hóa sâu giảm phụ thuộc linh kiện ngoại tại {target.Name}.",
            ("RU", 2036) => $"Tái định vị cơ cấu sang cụm năng lượng–vật liệu chiến lược, nông sản và kỹ thuật số tại {target.Name}.",

            ("EU", 2026) => $"Áp dụng đầy đủ thuế biên giới carbon CBAM & kích hoạt các nhà máy chip EU Chips Act tại {target.Name}.",
            ("EU", 2027) => $"Đường ống hydro xanh công nghiệp & điện gió Biển Bắc hòa lưới mạnh phục vụ {target.Name}.",
            ("EU", 2028) => $"Chuyển đổi dây chuyền sản xuất ô tô sang nền tảng phần mềm – pin EV thế hệ mới ở {target.Name}.",
            ("EU", 2029) => $"Chuẩn hóa thị trường vốn xanh & AI công nghiệp theo khung AI Act minh bạch tại {target.Name}.",
            ("EU", 2030) => $"Mục tiêu Fit-for-55 tạo làn sóng đầu tư nâng cấp lưới điện và thép xanh quanh {target.Name}.",
            ("EU", 2031) => $"Mở rộng siêu máy tính lượng tử EuroHPC & dược phẩm sinh học thế hệ mới tại {target.Name}.",
            ("EU", 2032) => $"Hạ tầng tái chế pin tuần hoàn đạt quy mô thương mại giảm phụ thuộc khoáng sản thô ở {target.Name}.",
            ("EU", 2033) => $"Hội nhập sâu hạ tầng đường sắt tốc độ cao & hành lang logistics tái thiết Đông Âu qua {target.Name}.",
            ("EU", 2034) => $"Công nghiệp chính xác, hàng không sạch và tài chính bền vững dẫn dắt tăng trưởng tại {target.Name}.",
            ("EU", 2035) => $"Cấm bán xe động cơ đốt trong mới thúc đẩy toàn bộ hệ sinh thái sạc & dịch vụ số ở {target.Name}.",
            ("EU", 2036) => $"Hoàn tất thập kỷ chuyển đổi kép Xanh–Số với trọng tâm {topRisingSectorName} tại {target.Name}.",

            _ => year switch
            {
                2026 => $"Làn sóng tái cấu trúc chuỗi cung ứng toàn cầu & giải ngân hạ tầng AI/bán dẫn mới tại {target.Name}.",
                2027 => $"Mở rộng cảng/logistics thông minh & kết nối dòng vốn xanh quốc tế vào {topRisingSectorName} ở {target.Name}.",
                2028 => $"Triển khai rộng rãi Fintech xuyên biên giới & tự động hóa sản xuất cấp 1 tại {target.Name}.",
                2029 => $"Tích hợp năng lượng tái tạo + lưu trữ BESS giúp giảm chi phí vận hành công nghiệp tại {target.Name}.",
                2030 => $"Cột mốc chuyển đổi xanh 2030 thúc đẩy nâng cấp tiêu chuẩn ESG toàn chuỗi giá trị ở {target.Name}.",
                2031 => $"Đầu tư hạ tầng dữ liệu đám mây vùng & AI doanh nghiệp nâng cao năng suất tại {target.Name}.",
                2032 => $"Doanh nghiệp địa phương tại {target.Name} tham gia sâu vào khâu thiết kế, R&D và dịch vụ kỹ thuật.",
                2033 => $"Cân bằng chuỗi cung ứng đa cực giúp {target.Name} hút mạnh vốn đầu tư mở rộng công suất mới.",
                2034 => $"Kinh tế tuần hoàn, dược sinh học và tự động hóa cao định hình mặt bằng biên lợi nhuận mới ở {target.Name}.",
                2035 => $"Hạ tầng giao thông – năng lượng thế hệ mới vận hành đồng bộ nâng vị thế cạnh tranh của {target.Name}.",
                _ => $"Tổng kết thập kỷ 2026–2036: {topRisingSectorName} trở thành trụ cột tăng trưởng chủ đạo tại {target.Name}."
            }
        };

        string risk = scenario switch
        {
            "stress" => $"Áp lực lãi suất thực neo cao, hàng rào thuế quan & đứt gãy cung ứng nguyên liệu chiến lược trong năm {year} tại {target.Name}.",
            "optimistic" => $"Nguy cơ thiếu hụt kỹ sư AI/bán dẫn bậc cao và tắc nghẽn công suất truyền tải điện sạch cục bộ năm {year} tại {target.Name}.",
            _ => year % 3 == 0
                ? $"Biến động tỷ giá, chi phí tuân thủ tiêu chuẩn carbon CBAM và cạnh tranh thu hút FDI năm {year} tại {target.Name}."
                : (year % 3 == 1
                    ? $"Độ trễ chuyển đổi kỹ năng nhân lực từ lao động phổ thông sang vận hành tự động hóa năm {year} tại {target.Name}."
                    : $"Rủi ro địa chính trị chuỗi cung ứng bán dẫn/khoáng sản và áp lực hạ tầng lưới điện năm {year} tại {target.Name}.")
        };

        return (catalyst, risk);
    }

    private static string InferSectorFromText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "INDUSTRY";
        var norm = AdminAtlasService.NormalizeSearchText(text);
        if (norm.Contains("tai chinh") || norm.Contains("ngan hang")) return "ECONOMY";
        if (norm.Contains("ai") || norm.Contains("ban dan") || norm.Contains("phan mem") || norm.Contains("cnc")) return "SCIENCE";
        if (norm.Contains("nang luong") || norm.Contains("dien") || norm.Contains("khi")) return "ENERGY";
        if (norm.Contains("cang") || norm.Contains("logistics") || norm.Contains("hang hai") || norm.Contains("van tai") || norm.Contains("air cargo")) return "TRANSPORT";
        if (norm.Contains("san bay") || norm.Contains("cao toc") || norm.Contains("ha tang")) return "CONSTRUCTION";
        if (norm.Contains("nong") || norm.Contains("thuy san")) return "AGRICULTURE";
        return "INDUSTRY";
    }

    private sealed record ResolvedTarget(
        string Code,
        string Name,
        string AdminPath,
        string CountryCode,
        int Level,
        string DominantSector,
        string LocalClusterTag,
        double Lat,
        double Lng,
        AdminUnitDto? AtlasUnit,
        GeoNode? DbNode);
}
