using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Data;

/// <summary>
/// Bộ mở rộng dữ liệu toàn cầu v3 (idempotent):
/// - Nút gốc Toàn cầu (WORLD, Level = -1) + Vùng Á-Âu &amp; Đông Âu (REG-EURASIA)
/// - 46+ quốc gia trọng điểm trên toàn bộ các châu lục (bao gồm Liên bang Nga RU)
/// - Chỉ số 8 nhóm ngành &amp; 28 phân ngành riêng biệt cho WORLD và TỪNG quốc gia (2026 &amp; 2036)
/// - Chuyển đổi lịch sử - tương lai chuyên biệt cho Nga, Anh, Pháp, Đài Loan, Brazil, Ả Rập Xê Út, UAE, Úc, Thổ Nhĩ Kỳ, Ba Lan...
/// - 185+ hành lang dòng chảy thương mại/vốn song phương cho năm 2026 (và mở rộng theo dòng thời gian)
/// </summary>
public static class GlobalCountriesExpansionSeeder
{
    private static readonly string[] AllSectors =
    {
        "SERVICES", "ECONOMY", "INDUSTRY", "SCIENCE", "TRANSPORT", "ENERGY", "CONSTRUCTION", "HEALTHCARE", "AGRICULTURE"
    };

    private static readonly int[] KeyYears =
    {
        -3000, 1000, 1760, 1950, 1995, 2010, 2020, 2026, 2031, 2036
    };

    private sealed record CountrySpec(
        string Code,
        string NameVi,
        string NameEn,
        string ParentCode,
        double Lat,
        double Lng,
        long Population,
        double AreaKm2,
        string CurrencyCode,
        string Summary,
        double Gdp2026UsdBn,
        double BaseGrowth2026Pct,
        Dictionary<string, double> SectorSharesPct,
        string[] TopSubIndustryBoosts
    );

    /// <summary>
    /// Chạy mở rộng dữ liệu toàn cầu một cách an toàn, idempotent (kiểm tra khóa trùng trước khi chèn).
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        await EconomicCompletenessSeeder.EnsureTransportSectorAndSubIndustriesAsync(db, ct);
        await EnsureRegionsAndCountriesAsync(db, ct);
        var nodes = await db.GeoNodes.AsNoTracking().ToListAsync(ct);
        var nodeMap = nodes.ToDictionary(x => x.Code, StringComparer.OrdinalIgnoreCase);

        await EnsureSectorAnnualMetricsAsync(db, nodeMap, ct);
        await EnsureVietnamProvinceMetricsAsync(db, nodeMap, ct);
        await EnsureSubIndustryMetricsAsync(db, nodeMap, ct);
        await EnsureIndustryTransitionsAsync(db, ct);
        await EnsureGlobalFlowEdgesAsync(db, nodeMap, ct);
        await EnsureGlobalProductsAsync(db, ct);
        await EconomicCompletenessSeeder.SeedAsync(db, ct);
    }

    private static async Task EnsureRegionsAndCountriesAsync(AppDbContext db, CancellationToken ct)
    {
        var existingCodes = (await db.GeoNodes.AsNoTracking().Select(x => x.Code).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toAdd = new List<GeoNode>();

        if (!existingCodes.Contains("WORLD"))
        {
            toAdd.Add(new GeoNode
            {
                Code = "WORLD",
                Name = "Toàn cầu",
                NameEn = "Global World",
                Level = -1,
                ParentCode = null,
                Lat = 22.0,
                Lng = 20.0,
                ZoomMin = 1,
                ZoomMax = 3,
                Population = 8_160_000_000,
                AreaKm2 = 148_940_000,
                CurrencyCode = "USD",
                Summary = "Tổng hợp kinh tế vĩ mô toàn cầu: 195 quốc gia, dòng chảy thương mại hàng hóa - dịch vụ, chuyển đổi năng lượng và AI."
            });
            existingCodes.Add("WORLD");
        }

        if (!existingCodes.Contains("REG-EURASIA"))
        {
            toAdd.Add(new GeoNode
            {
                Code = "REG-EURASIA",
                Name = "Á-Âu & Đông Âu",
                NameEn = "Eurasia & Eastern Europe",
                Level = 0,
                ParentCode = "WORLD",
                Lat = 55.5,
                Lng = 52.0,
                ZoomMin = 1,
                ZoomMax = 5,
                Population = 285_000_000,
                AreaKm2 = 21_800_000,
                CurrencyCode = "USD",
                Summary = "Hành lang năng lượng, ngũ cốc, khoáng sản chiến lược, công nghiệp nặng và tuyến kết nối Á-Âu."
            });
            existingCodes.Add("REG-EURASIA");
        }

        foreach (var spec in BuildCountrySpecs())
        {
            if (existingCodes.Contains(spec.Code)) continue;
            toAdd.Add(new GeoNode
            {
                Code = spec.Code,
                Name = spec.NameVi,
                NameEn = spec.NameEn,
                Level = 1,
                ParentCode = spec.ParentCode,
                Lat = spec.Lat,
                Lng = spec.Lng,
                ZoomMin = 2,
                ZoomMax = 7,
                Population = spec.Population,
                AreaKm2 = spec.AreaKm2,
                CurrencyCode = spec.CurrencyCode,
                Summary = spec.Summary
            });
            existingCodes.Add(spec.Code);
        }

        // Bổ sung 6 tỉnh/thành phố công nghiệp - FDI trọng điểm của Việt Nam (Level = 2, ParentCode = "VN")
        var vnProvinces = new (string Code, string NameVi, string NameEn, double Lat, double Lng, long Pop, double Area, string Summary)[]
        {
            ("VN-TN", "Thái Nguyên", "Thai Nguyen", 21.5942, 105.8482, 1_340_000, 3527, "Tổ hợp sản xuất điện thoại và linh kiện Samsung SEVT, công nghiệp chế tạo và luyện kim phía Bắc."),
            ("VN-BG", "Bắc Giang", "Bac Giang", 21.2731, 106.1946, 1_920_000, 3896, "Thủ phủ lắp ráp máy chủ AI, hệ sinh thái Foxconn, Luxshare, JA Solar và khu công nghiệp công nghệ cao."),
            ("VN-QN", "Quảng Ninh", "Quang Ninh", 20.9599, 107.0425, 1_380_000, 6178, "Khu kinh tế ven biển Quảng Yên - Vân Đồn, cảng Cái Lân, cụm điện mặt trời JinkoSolar và du lịch vịnh Hạ Long."),
            ("VN-DNA", "Đồng Nai", "Dong Nai", 10.9574, 106.8427, 3_310_000, 5864, "Cảng Hàng không Quốc tế Long Thành, cụm KCN Amata - Nhơn Trạch - Long Đức và công nghiệp phụ trợ Nhật-Hàn-Mỹ."),
            ("VN-VT", "Bà Rịa – Vũng Tàu", "Ba Ria - Vung Tau", 10.4114, 107.1362, 1_190_000, 1981, "Cảng nước sâu Cái Mép - Thị Vải kết nối tàu mẹ trực tiếp đi Mỹ/EU, Tổ hợp Hóa dầu Long Sơn và trung tâm điện gió ngoài khơi."),
            ("VN-LA", "Long An", "Long An", 10.5359, 106.4137, 1_750_000, 4495, "Cửa ngõ công nghiệp xanh kết nối TP.HCM với ĐBSCL, cảng quốc tế Long An, kho lạnh và chế biến thực phẩm xuất khẩu.")
        };

        foreach (var pv in vnProvinces)
        {
            if (existingCodes.Contains(pv.Code)) continue;
            toAdd.Add(new GeoNode
            {
                Code = pv.Code,
                Name = pv.NameVi,
                NameEn = pv.NameEn,
                Level = 2,
                ParentCode = "VN",
                Lat = pv.Lat,
                Lng = pv.Lng,
                ZoomMin = 5,
                ZoomMax = 10,
                Population = pv.Pop,
                AreaKm2 = pv.Area,
                CurrencyCode = "VND",
                Summary = pv.Summary
            });
            existingCodes.Add(pv.Code);
        }

        if (toAdd.Count > 0)
        {
            db.GeoNodes.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }

        // Gắn ParentCode = "WORLD" cho các vùng Level 0 chưa có cha để cây breadcrumb đi thẳng về Toàn cầu
        var orphanRegions = await db.GeoNodes
            .Where(x => x.Level == 0 && x.ParentCode == null)
            .ToListAsync(ct);
        if (orphanRegions.Count > 0)
        {
            foreach (var reg in orphanRegions)
            {
                reg.ParentCode = "WORLD";
            }
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureSectorAnnualMetricsAsync(
        AppDbContext db,
        Dictionary<string, GeoNode> nodeMap,
        CancellationToken ct)
    {
        var profiles = BuildAllEconomyProfiles();
        var geoKeys = profiles.Keys.ToList();
        var existingMetrics = await db.SectorAnnualMetrics
            .Where(x => geoKeys.Contains(x.GeoCode))
            .ToListAsync(ct);

        var existingLookup = existingMetrics.ToDictionary(
            x => $"{x.GeoCode}|{x.SectorCode}|{x.Year}",
            StringComparer.OrdinalIgnoreCase);

        var toInsert = new List<SectorAnnualMetric>();
        bool hasUpdates = false;

        foreach (var (geoCode, prof) in profiles)
        {
            if (!nodeMap.ContainsKey(geoCode)) continue;

            foreach (var yr in KeyYears)
            {
                double eraMult = yr switch
                {
                    <= -2000 => 0.008,
                    <= 1000 => 0.025,
                    <= 1760 => 0.06,
                    <= 1950 => 0.14,
                    <= 1995 => 0.34,
                    <= 2010 => 0.62,
                    <= 2020 => 0.84,
                    <= 2026 => 1.0,
                    <= 2031 => 1.0 + 5 * (prof.BaseGrowth2026Pct / 100.0),
                    _ => 1.0 + 10 * (prof.BaseGrowth2026Pct / 100.0) * 1.08
                };

                bool isForecast = yr >= 2027;
                double totalGdpAtYear = prof.Gdp2026UsdBn * eraMult;

                foreach (var sec in AllSectors)
                {
                    double sharePct = prof.SectorSharesPct.TryGetValue(sec, out var sPct) ? sPct : 10.0;
                    // Điều chỉnh chuyển dịch cơ cấu theo thời gian: cổ đại nặng nông nghiệp, tương lai nặng dịch vụ/khoa học/năng lượng
                    double adjShare = AdjustShareByEra(sec, sharePct, yr);
                    double secGdp = Math.Round(Math.Max(0.05, totalGdpAtYear * (adjShare / 100.0)), 2);

                    double secGrowth = ComputeSectorGrowth(prof.BaseGrowth2026Pct, sec, geoCode, yr);
                    double indexVal = ComputeSectorIndex(adjShare, prof.Gdp2026UsdBn, secGrowth, yr);
                    double empShare = ComputeEmploymentShare(adjShare, sec, yr);
                    double svcImpact = Math.Round(Math.Clamp(indexVal / 9.5 + secGrowth * 1.4, 10, 98), 1);
                    double spread = isForecast ? (yr - 2026) * 0.026 * indexVal : 0;

                    var key = $"{geoCode}|{sec}|{yr}";
                    if (existingLookup.TryGetValue(key, out var ex))
                    {
                        // Hiệu chỉnh lại năm 2026, 2031 & 2036 nếu bản ghi cũ chưa được cân bằng tỷ trọng GDP thực tế của quốc gia
                        // Bỏ qua ghi DB nếu dữ liệu đã khớp để tránh ghi dư thừa lên Neon mỗi lần khởi động
                        if (yr is 2026 or 2031 or 2036 &&
                            (Math.Abs(ex.GdpBillionUsd - secGdp) > 0.01 ||
                             Math.Abs(ex.GrowthRatePct - secGrowth) > 0.01))
                        {
                            ex.GdpBillionUsd = secGdp;
                            ex.GrowthRatePct = secGrowth;
                            ex.IndexValue = indexVal;
                            ex.EmploymentSharePct = empShare;
                            ex.ServiceImpactScore = svcImpact;
                            ex.ConfidenceLow = Math.Round(Math.Max(5, indexVal - spread), 1);
                            ex.ConfidenceHigh = Math.Round(Math.Min(1000, indexVal + spread), 1);
                            hasUpdates = true;
                        }
                    }
                    else
                    {
                        toInsert.Add(new SectorAnnualMetric
                        {
                            GeoCode = geoCode,
                            SectorCode = sec,
                            Year = yr,
                            IndexValue = indexVal,
                            GdpBillionUsd = secGdp,
                            GrowthRatePct = secGrowth,
                            EmploymentSharePct = empShare,
                            ServiceImpactScore = svcImpact,
                            IsForecast = isForecast,
                            ConfidenceLow = Math.Round(Math.Max(5, indexVal - spread), 1),
                            ConfidenceHigh = Math.Round(Math.Min(1000, indexVal + spread), 1),
                            SourceNote = isForecast
                                ? "Dự báo Kinh tế v3 (2027–2036)"
                                : (yr < 1950 ? "Ước lượng Lịch sử Maddison/MacroAtlas" : "IMF WEO / World Bank / Thống kê Quốc gia")
                        });
                    }
                }
            }
        }

        if (hasUpdates)
        {
            await db.SaveChangesAsync(ct);
        }

        if (toInsert.Count > 0)
        {
            await BatchInsertAsync(db, toInsert, 800, ct);
        }
    }

    private static async Task EnsureVietnamProvinceMetricsAsync(
        AppDbContext db,
        Dictionary<string, GeoNode> nodeMap,
        CancellationToken ct)
    {
        var provinceShares = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["VN-TN"] = 0.032,
            ["VN-BG"] = 0.030,
            ["VN-QN"] = 0.036,
            ["VN-DNA"] = 0.052,
            ["VN-VT"] = 0.044,
            ["VN-LA"] = 0.026
        };

        var targetCodes = provinceShares.Keys.Where(nodeMap.ContainsKey).ToList();
        if (targetCodes.Count == 0) return;

        var existingMetrics = await db.SectorAnnualMetrics
            .Where(x => targetCodes.Contains(x.GeoCode))
            .ToListAsync(ct);

        var existingLookup = existingMetrics.ToDictionary(
            x => $"{x.GeoCode}|{x.SectorCode}|{x.Year}",
            StringComparer.OrdinalIgnoreCase);

        var vnMetrics = await db.SectorAnnualMetrics.AsNoTracking()
            .Where(x => x.GeoCode == "VN")
            .ToListAsync(ct);

        if (vnMetrics.Count == 0) return;

        var toInsert = new List<SectorAnnualMetric>();
        bool hasUpdates = false;
        foreach (var geoCode in targetCodes)
        {
            double ratio = provinceShares[geoCode];
            foreach (var m in vnMetrics)
            {
                double targetGdp = Math.Round(Math.Max(0.05, m.GdpBillionUsd * ratio), 2);
                double targetGrowth = Math.Round(m.GrowthRatePct + 0.8, 2);
                var key = $"{geoCode}|{m.SectorCode}|{m.Year}";
                if (existingLookup.TryGetValue(key, out var ex))
                {
                    // Đồng bộ lại các năm mốc 9 ngành nếu bản ghi tỉnh cũ từ v5.0 vẫn mang tỷ trọng SERVICES 8 ngành
                    if (m.Year is 2026 or 2031 or 2036 &&
                        (Math.Abs(ex.GdpBillionUsd - targetGdp) > 0.01 ||
                         Math.Abs(ex.GrowthRatePct - targetGrowth) > 0.01))
                    {
                        ex.GdpBillionUsd = targetGdp;
                        ex.GrowthRatePct = targetGrowth;
                        ex.IndexValue = m.IndexValue;
                        ex.EmploymentSharePct = m.EmploymentSharePct;
                        ex.ServiceImpactScore = m.ServiceImpactScore;
                        ex.ConfidenceLow = m.ConfidenceLow;
                        ex.ConfidenceHigh = m.ConfidenceHigh;
                        hasUpdates = true;
                    }
                    continue;
                }

                var created = new SectorAnnualMetric
                {
                    GeoCode = geoCode,
                    SectorCode = m.SectorCode,
                    Year = m.Year,
                    IndexValue = m.IndexValue,
                    GdpBillionUsd = targetGdp,
                    GrowthRatePct = targetGrowth,
                    EmploymentSharePct = m.EmploymentSharePct,
                    ServiceImpactScore = m.ServiceImpactScore,
                    IsForecast = m.IsForecast,
                    ConfidenceLow = m.ConfidenceLow,
                    ConfidenceHigh = m.ConfidenceHigh,
                    SourceNote = "Tổng cục Thống kê Việt Nam / Quy hoạch Tỉnh 2026–2036"
                };
                toInsert.Add(created);
                existingLookup[key] = created;
            }
        }

        if (hasUpdates)
        {
            await db.SaveChangesAsync(ct);
        }

        if (toInsert.Count > 0)
        {
            await BatchInsertAsync(db, toInsert, 800, ct);
        }
    }

    private static async Task EnsureSubIndustryMetricsAsync(
        AppDbContext db,
        Dictionary<string, GeoNode> nodeMap,
        CancellationToken ct)
    {
        var subs = await db.SubIndustries.AsNoTracking().ToListAsync(ct);
        if (subs.Count == 0) return;

        var profiles = BuildAllEconomyProfiles();
        var geoKeys = profiles.Keys.ToList();
        var subYears = new[] { 2026, 2036 };

        var existingRows = await db.SubIndustryMetrics
            .Where(x => geoKeys.Contains(x.GeoCode) && subYears.Contains(x.Year))
            .ToListAsync(ct);

        var existingLookup = existingRows.ToDictionary(
            x => $"{x.GeoCode}|{x.SubIndustryCode}|{x.Year}",
            StringComparer.OrdinalIgnoreCase);

        var toInsert = new List<SubIndustryMetric>();
        bool hasUpdates = false;

        foreach (var (geoCode, prof) in profiles)
        {
            if (!nodeMap.ContainsKey(geoCode)) continue;
            var boostSet = prof.TopSubIndustryBoosts.ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var yr in subYears)
            {
                // Tính tỷ trọng thô theo từng nhóm ngành của chính quốc gia này rồi chuẩn hóa đúng 100%
                var rawWeights = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                foreach (var sub in subs)
                {
                    double sectorShare = prof.SectorSharesPct.TryGetValue(sub.SectorCode, out var ss) ? ss : 8.0;
                    int siblings = subs.Count(x => x.SectorCode == sub.SectorCode);
                    double baseWeight = sectorShare / Math.Max(1, siblings);

                    if (boostSet.Contains(sub.Code)) baseWeight *= 1.55;
                    if (yr >= 2036 && sub.MaturityStage == "Emerging") baseWeight *= 1.32;
                    if (yr >= 2036 && sub.MaturityStage == "Declining") baseWeight *= 0.62;
                    if (geoCode == "RU" && sub.Code is "SOLAR_WIND" or "CARBON_CREDITS") baseWeight *= 0.8;
                    if (geoCode == "RU" && sub.Code is "CLOUD_CYBER" or "AI_AUTOMATION" or "INDUSTRIAL_ROBOTICS" or "PRECISION_CNC" or "AGRITECH_PRECISION") baseWeight *= 1.38;

                    rawWeights[sub.Code] = Math.Max(0.25, baseWeight);
                }

                double totalRaw = rawWeights.Values.Sum();

                foreach (var sub in subs)
                {
                    double sharePct = Math.Round((rawWeights[sub.Code] / totalRaw) * 100.0, 2);
                    bool isBoosted = boostSet.Contains(sub.Code);
                    double secGrowth = ComputeSectorGrowth(prof.BaseGrowth2026Pct, sub.SectorCode, geoCode, yr);
                    double growth = Math.Round(Math.Clamp(
                        secGrowth + (sub.MaturityStage == "Emerging" ? 5.8 : sub.MaturityStage == "Growing" ? 2.4 : sub.MaturityStage == "Declining" ? -3.2 : 0.4)
                        + (isBoosted ? 2.8 : 0) + (yr >= 2036 ? 1.2 : 0),
                        -4.0, 28.5), 2);

                    double score = Math.Round(Math.Clamp(
                        (isBoosted ? 84 : sub.MaturityStage == "Emerging" ? 76 : sub.MaturityStage == "Growing" ? 68 : sub.MaturityStage == "Declining" ? 41 : 57)
                        + (growth * 0.45),
                        28, 97), 1);

                    double globalScore = Math.Round(Math.Clamp(
                        sub.Code == "CRYPTO_WEB3" ? 72 : score + 3.5,
                        30, 98), 1);

                    double policyScore = sub.Code == "CRYPTO_WEB3"
                        ? (geoCode is "US" or "SG" or "AE" or "CH" or "GB" ? 58 : 22)
                        : (isBoosted ? 78 : sub.MaturityStage == "Declining" ? -12 : 42);

                    string rec = sub.Code == "CRYPTO_WEB3"
                        ? "THEO DÕI TOÀN CẦU"
                        : score >= 74 ? "NÊN ĐẦU TƯ"
                        : (sub.MaturityStage == "Declining" || score < 45) ? "TRÁNH / CHUYỂN ĐỔI"
                        : "THEO DÕI";

                    string localNote = BuildCountrySubNote(geoCode, prof.NameVi, sub, yr, isBoosted);
                    string rationale = BuildCountrySubRationale(prof.NameVi, sub, sharePct, growth, isBoosted);

                    var key = $"{geoCode}|{sub.Code}|{yr}";
                    if (existingLookup.TryGetValue(key, out var ex))
                    {
                        if (ex.SharePct <= 0.01 || Math.Abs(ex.SharePct - 3.5) < 0.001 || Math.Abs(ex.SharePct - sharePct) > 0.001)
                        {
                            ex.SharePct = sharePct;
                            hasUpdates = true;
                        }
                    }
                    else
                    {
                        toInsert.Add(new SubIndustryMetric
                        {
                            GeoCode = geoCode,
                            SubIndustryCode = sub.Code,
                            Year = yr,
                            GrowthRatePct = growth,
                            SharePct = sharePct,
                            InvestmentScore = score,
                            GlobalTrajectoryScore = globalScore,
                            PolicySupportScore = policyScore,
                            LocalMaturityNote = localNote,
                            CrowdingOutRisk = sub.MaturityStage == "Declining" ? "Cao" : (isBoosted ? "Thấp" : "Trung bình"),
                            Recommendation = rec,
                            Rationale = rationale
                        });
                    }
                }
            }
        }

        if (hasUpdates)
        {
            await db.SaveChangesAsync(ct);
        }

        if (toInsert.Count > 0)
        {
            await BatchInsertAsync(db, toInsert, 800, ct);
        }
    }

    private static async Task EnsureIndustryTransitionsAsync(AppDbContext db, CancellationToken ct)
    {
        var existingKeys = (await db.IndustryTransitions.AsNoTracking()
            .Select(x => new { x.GeoCode, x.FromYear, x.ToYear, x.FromIndustryName })
            .ToListAsync(ct))
            .Select(x => $"{x.GeoCode}|{x.FromYear}|{x.ToYear}|{x.FromIndustryName}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var candidates = BuildGlobalTransitions();
        var toAdd = candidates
            .Where(t => !existingKeys.Contains($"{t.GeoCode}|{t.FromYear}|{t.ToYear}|{t.FromIndustryName}"))
            .ToList();

        if (toAdd.Count > 0)
        {
            db.IndustryTransitions.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureGlobalFlowEdgesAsync(
        AppDbContext db,
        Dictionary<string, GeoNode> nodeMap,
        CancellationToken ct)
    {
        var existingKeys = (await db.SectorFlowEdges.AsNoTracking()
            .Select(x => new { x.Year, x.SectorCode, x.SourceGeoCode, x.TargetGeoCode })
            .ToListAsync(ct))
            .Select(x => $"{x.Year}|{x.SectorCode}|{x.SourceGeoCode}|{x.TargetGeoCode}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var corridors = BuildGlobalBilateralCorridors();
        var targetYears = new[] { 2010, 2020, 2026, 2031, 2036 };
        var toAdd = new List<SectorFlowEdge>();

        foreach (var yr in targetYears)
        {
            double yrMult = yr switch
            {
                2010 => 0.52,
                2020 => 0.78,
                2026 => 1.00,
                2031 => 1.24,
                _ => 1.52
            };

            foreach (var c in corridors)
            {
                // Các tuyến tái định tuyến đặc thù của Nga từ 2022 trở đi phản ánh đúng bối cảnh 2026-2036
                if (yr < 2022 && (c.Src == "RU" || c.Tgt == "RU") && c.Label.Contains("tái định tuyến", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!nodeMap.TryGetValue(c.Src, out var src) || !nodeMap.TryGetValue(c.Tgt, out var tgt))
                {
                    continue;
                }

                var key = $"{yr}|{c.Sector}|{c.Src}|{c.Tgt}";
                if (existingKeys.Contains(key)) continue;

                double vol = Math.Round(c.Vol2026UsdBn * yrMult, 2);
                double intensity = Math.Round(Math.Clamp(35 + Math.Log10(Math.Max(1.0, vol)) * 28, 22, 99), 1);
                double growth = yr >= 2027 ? Math.Round(c.GrowthPct * 1.08, 2) : c.GrowthPct;

                toAdd.Add(new SectorFlowEdge
                {
                    Year = yr,
                    SectorCode = c.Sector,
                    SubIndustryCode = c.SubCode,
                    SourceGeoCode = c.Src,
                    TargetGeoCode = c.Tgt,
                    SourceLat = src.Lat,
                    SourceLng = src.Lng,
                    TargetLat = tgt.Lat,
                    TargetLng = tgt.Lng,
                    FlowIntensity = intensity,
                    VolumeBillionUsd = vol,
                    GrowthRatePct = growth,
                    DirectionLabel = c.Label,
                    Narrative = c.Narrative
                });
                existingKeys.Add(key);
            }
        }

        if (toAdd.Count > 0)
        {
            await BatchInsertAsync(db, toAdd, 800, ct);
        }
    }

    private static async Task EnsureGlobalProductsAsync(AppDbContext db, CancellationToken ct)
    {
        var existingCodes = (await db.EconomicProducts.AsNoTracking()
            .Select(x => x.Code)
            .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var extraProducts = new List<EconomicProduct>
        {
            new()
            {
                Code = "ENG-RU-LNG-PIPE",
                NameVi = "Khí đốt Đường ống & LNG Bắc Cực",
                NameEn = "Pipeline Natural Gas & Arctic LNG",
                HsCode = "2711.21",
                SectorCode = "ENERGY",
                SubIndustryCode = "SOLAR_WIND",
                EraTag = "Hiện đại 2026",
                PrimaryRegions = "RU,CN,TR,KZ,QA,AU,US",
                ExportHub = "Nga (Siberia/Yamal), Qatar, Mỹ, Úc",
                ImportHub = "Trung Quốc, Thổ Nhĩ Kỳ, EU, Nhật Bản",
                MarketSizeUsdBn = 680,
                GrossMarginPct = 39,
                Cagr2026To2036Pct = 6.2,
                ReplacesProduct = "Than đá phát thải cao",
                NextGenReplacement = "Hydro xanh & Lò phản ứng hạt nhân nhỏ SMR",
                ValueChainSummary = "Khai thác mỏ khí -> Đường ống Power of Siberia / Hóa lỏng LNG -> Nhiệt điện & Hóa chất",
                ActionableOpportunityVi = "Cung cấp thiết bị van công nghiệp, vật liệu bảo ôn nhiệt độ cực thấp và dịch vụ logistics cảng LNG châu Á.",
                InvestmentVerdict = "TÍCH LŨY",
                EvidenceUrl = "https://www.iea.org/reports/gas-market-report",
                SummaryVi = "Nguồn năng lượng chuyển tiếp trọng yếu định hình lại bản đồ thương mại Á-Âu."
            },
            new()
            {
                Code = "SCI-RU-SMR-NUCLEAR",
                NameVi = "Lò phản ứng Hạt nhân Mô-đun Nhỏ (SMR)",
                NameEn = "Small Modular Nuclear Reactors (SMR)",
                HsCode = "8401.10",
                SectorCode = "SCIENCE",
                SubIndustryCode = "AI_AUTOMATION",
                EraTag = "Tương lai 2036",
                PrimaryRegions = "RU,US,FR,CN,KR,GB,CA",
                ExportHub = "Nga (Rosatom), Mỹ, Pháp, Hàn Quốc",
                ImportHub = "Trung Á, Trung Đông, Đông Nam Á, Đông Âu",
                MarketSizeUsdBn = 145,
                GrossMarginPct = 34,
                Cagr2026To2036Pct = 21.4,
                ReplacesProduct = "Nhà máy điện than & điện hạt nhân thế hệ II cồng kềnh",
                NextGenReplacement = "Năng lượng nhiệt hạch thương mại (Fusion)",
                ValueChainSummary = "Làm giàu nhiên liệu -> Chế tạo mô-đun lò -> Cấp điện nền 24/7 cho Data Center AI",
                ActionableOpportunityVi = "Đầu tư chuỗi cung ứng cơ khí chính xác chịu áp lực cao và hệ thống điều khiển số cho trạm điện nền AI.",
                InvestmentVerdict = "ĐẦU TƯ MẠNH",
                EvidenceUrl = "https://www.world-nuclear.org/information-library/nuclear-fuel-cycle/nuclear-power-reactors/small-nuclear-power-reactors.aspx",
                SummaryVi = "Giải pháp điện nền không carbon cho trung tâm dữ liệu AI và các khu công nghiệp biệt lập."
            },
            new()
            {
                Code = "AG-EURASIA-WHEAT",
                NameVi = "Lúa mì & Ngũ cốc Chiến lược Biển Đen",
                NameEn = "Black Sea Strategic Wheat & Grain",
                HsCode = "1001.99",
                SectorCode = "AGRICULTURE",
                SubIndustryCode = "AGRITECH_PRECISION",
                EraTag = "Hiện đại 2026",
                PrimaryRegions = "RU,UA,KZ,EG,TR,BR,US,CA,AU",
                ExportHub = "Nga, Ukraine, Mỹ, Canada, Brazil, Úc",
                ImportHub = "Ai Cập, Thổ Nhĩ Kỳ, Indonesia, Trung Đông, Châu Phi",
                MarketSizeUsdBn = 240,
                GrossMarginPct = 18,
                Cagr2026To2036Pct = 4.5,
                ReplacesProduct = "Canh tác quảng canh phụ thuộc thời tiết",
                NextGenReplacement = "Giống chịu hạn chỉnh sửa gen & Nông nghiệp chính xác AI",
                ValueChainSummary = "Canh tác cơ giới hóa -> Kho cảng ngũ cốc -> Tàu hàng rời -> Xay xát lương thực",
                ActionableOpportunityVi = "Phát triển dịch vụ cảng rời, bảo hiểm chuỗi cung ứng lương thực và công nghệ bảo quản silo thông minh.",
                InvestmentVerdict = "TÍCH LŨY",
                EvidenceUrl = "https://www.fao.org/worldfoodsituation/csdb/en/",
                SummaryVi = "Trụ cột an ninh lương thực toàn cầu với Nga chiếm hơn 20% lượng lúa mì xuất khẩu thế giới."
            },
            new()
            {
                Code = "IND-POTASH-FERT",
                NameVi = "Phân bón Kali & Amoniac Công nghiệp",
                NameEn = "Potash & Nitrogen Industrial Fertilizers",
                HsCode = "3104.20",
                SectorCode = "INDUSTRY",
                SubIndustryCode = "PRECISION_CNC",
                EraTag = "Hiện đại 2026",
                PrimaryRegions = "RU,CA,BR,IN,CN,MA,SA",
                ExportHub = "Nga, Canada, Ma-rốc, Ả Rập Xê Út",
                ImportHub = "Brazil, Ấn Độ, Mỹ, Đông Nam Á",
                MarketSizeUsdBn = 195,
                GrossMarginPct = 29,
                Cagr2026To2036Pct = 5.4,
                ReplacesProduct = "Phân bón hóa học phát thải cao truyền thống",
                NextGenReplacement = "Amoniac xanh & Phân bón vi sinh giải phóng chậm",
                ValueChainSummary = "Khai thác quặng kali / khí tự nhiên -> Tổng hợp hóa chất -> Phân phối nông nghiệp",
                ActionableOpportunityVi = "Thương mại B2B vật tư nông nghiệp và công nghệ phân bón giải phóng có kiểm soát giúp tăng 15% năng suất.",
                InvestmentVerdict = "TÍCH LŨY",
                EvidenceUrl = "https://www.worldbank.org/en/research/commodity-markets",
                SummaryVi = "Đầu vào không thể thiếu của nông nghiệp Nam Mỹ và châu Á."
            }
        };

        var toAdd = extraProducts.Where(p => !existingCodes.Contains(p.Code)).ToList();
        if (toAdd.Count > 0)
        {
            db.EconomicProducts.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private static double AdjustShareByEra(string sector, double share2026, int year)
    {
        if (year < 0)
        {
            return sector switch
            {
                "AGRICULTURE" => 55.5,
                "SERVICES" => 14.0,
                "CONSTRUCTION" => 10.0,
                "INDUSTRY" => 8.0,
                "ECONOMY" => 5.0,
                "TRANSPORT" => 2.5,
                "HEALTHCARE" => 2.0,
                "SCIENCE" => 1.5,
                _ => 1.5
            };
        }
        if (year < 1800)
        {
            return sector switch
            {
                "AGRICULTURE" => 41.5,
                "SERVICES" => 18.0,
                "INDUSTRY" => 14.0,
                "CONSTRUCTION" => 9.0,
                "ECONOMY" => 6.0,
                "TRANSPORT" => 3.5,
                "SCIENCE" => 3.5,
                "HEALTHCARE" => 2.5,
                _ => 2.0
            };
        }
        if (year < 1990)
        {
            double delta = sector switch
            {
                "INDUSTRY" => 5.0,
                "AGRICULTURE" => 4.0,
                "SCIENCE" => -4.0,
                "SERVICES" => -3.5,
                "TRANSPORT" => -1.5,
                _ => 0
            };
            return Math.Max(1.5, share2026 + delta);
        }
        if (year >= 2031)
        {
            double delta = sector switch
            {
                "SCIENCE" => 3.2,
                "SERVICES" => 1.1,
                "TRANSPORT" => 1.1,
                "ENERGY" => 1.4,
                "HEALTHCARE" => 0.9,
                "AGRICULTURE" => -2.2,
                "INDUSTRY" => -2.6,
                "CONSTRUCTION" => -1.8,
                _ => -1.1
            };
            return Math.Max(1.2, Math.Round(share2026 + delta, 1));
        }
        return share2026;
    }

    private static double ComputeSectorGrowth(double baseGrowth, string sector, string geoCode, int year)
    {
        if (year < 1500) return 0.7;
        if (year < 1900) return 2.2;
        if (year == 2020)
        {
            return sector is "HEALTHCARE" or "SCIENCE" ? 6.5 : (sector == "SERVICES" ? -3.4 : -2.2);
        }
        double offset = sector switch
        {
            "SCIENCE" => 4.4,
            "TRANSPORT" => geoCode is "SG" or "AE" or "VN" or "NL" or "PL" ? 3.2 : 2.2,
            "SERVICES" => 1.4,
            "ENERGY" => geoCode == "RU" ? 1.8 : 2.9,
            "HEALTHCARE" => 2.1,
            "ECONOMY" => 0.8,
            "INDUSTRY" => geoCode is "VN" or "IN" or "ID" or "RU" ? 1.7 : -0.4,
            "CONSTRUCTION" => geoCode is "SA" or "AE" or "VN" or "IN" ? 2.4 : -0.3,
            "AGRICULTURE" => -1.4,
            _ => 0
        };
        if (year >= 2027) offset += 0.6;
        return Math.Round(Math.Clamp(baseGrowth + offset, -3.5, 16.5), 2);
    }

    private static double ComputeSectorIndex(double sharePct, double gdp2026, double growth, int year)
    {
        double eraBase = year switch
        {
            <= -2000 => 32,
            <= 1000 => 65,
            <= 1760 => 115,
            <= 1950 => 210,
            <= 1995 => 340,
            <= 2010 => 465,
            <= 2020 => 540,
            <= 2026 => 610,
            <= 2031 => 695,
            _ => 785
        };
        double scaleBoost = Math.Min(160, Math.Log10(Math.Max(10, gdp2026)) * 32);
        return Math.Round(Math.Clamp(eraBase + scaleBoost + sharePct * 3.8 + growth * 7.5, 15, 995), 1);
    }

    private static double ComputeEmploymentShare(double gdpShare, string sector, int year)
    {
        if (year < 1800)
        {
            return sector == "AGRICULTURE" ? 71.0 : Math.Round(gdpShare * 0.6, 1);
        }
        double factor = sector switch
        {
            "AGRICULTURE" => 1.65,
            "SERVICES" => 1.15,
            "TRANSPORT" => 1.05,
            "ENERGY" => 0.28,
            "SCIENCE" => 0.55,
            _ => 0.92
        };
        return Math.Round(Math.Clamp(gdpShare * factor, 0.8, 65.0), 1);
    }

    private static string BuildCountrySubNote(string geoCode, string geoName, SubIndustry sub, int yr, bool isBoosted)
    {
        if (sub.Code == "CRYPTO_WEB3")
        {
            return geoCode switch
            {
                "RU" => "Nga hợp pháp hóa khai thác crypto công nghiệp & thử nghiệm thanh toán xuyên biên giới B2B từ 2024–2026.",
                "US" => "ETF Spot BTC/ETH và khung Stablecoin liên bang dẫn dắt dòng vốn tổ chức Phố Wall.",
                "AE" or "SG" or "CH" => "Trung tâm tài sản số chuẩn hóa toàn cầu (VARA Dubai, MAS Singapore, Crypto Valley Thụy Sĩ).",
                _ => $"Theo dõi xu hướng Tokenization (RWA) và thanh toán số quốc tế tại {geoName} ({yr})."
            };
        }
        if (geoCode == "RU")
        {
            return sub.Code switch
            {
                "AI_AUTOMATION" => "Phát triển hệ sinh thái AI chủ quyền (Yandex/Sber GigaChat) và tự động hóa công nghiệp nội địa.",
                "CLOUD_CYBER" => "Mở rộng trung tâm dữ liệu nội địa, an ninh mạng quốc gia và hạ tầng thanh toán SPFS.",
                "INDUSTRIAL_ROBOTICS" => "Tăng tốc tự động hóa nhà máy cơ khí, luyện kim và quốc phòng thay thế nguồn cung phương Tây.",
                "AGRITECH_PRECISION" => "Nông nghiệp quy mô lớn tại vùng đất đen Kuban dẫn đầu xuất khẩu lúa mì toàn cầu.",
                _ => $"Tái cấu trúc chuỗi cung ứng Á-Âu cho {sub.Name} tại Liên bang Nga ({yr})."
            };
        }
        return isBoosted
            ? $"Ngành mũi nhọn chiến lược đóng góp cao vào tăng trưởng {geoName} giai đoạn {yr}."
            : $"Vận hành ổn định theo cơ cấu kinh tế thực tế của {geoName} năm {yr}.";
    }

    private static string BuildCountrySubRationale(string geoName, SubIndustry sub, double sharePct, double growth, bool isBoosted)
    {
        string driver = isBoosted ? "Lợi thế cạnh tranh cốt lõi" : "Cân bằng cung cầu nội địa";
        return $"{driver} tại {geoName}: chiếm {sharePct:0.##}% cơ cấu phân ngành, tốc độ tăng trưởng {growth:+0.0;-0.0;0.0}%/năm với biên lợi nhuận bình quân ~{sub.AvgMarginPct:0.#}%.";
    }

    private static List<CountrySpec> BuildCountrySpecs() => new()
    {
        // Á-Âu & Đông Âu (REG-EURASIA / REG-EU)
        new("RU", "Liên bang Nga", "Russia", "REG-EURASIA", 55.75, 37.62, 144_200_000, 17_098_246, "RUB",
            "Cường quốc năng lượng, khoáng sản, lúa mì, hạt nhân dân dụng và công nghiệp phần mềm chủ quyền lớn nhất Á-Âu.",
            2240, 2.8,
            Sec(services: 22.0, economy: 10.0, industry: 20.0, science: 6.5, energy: 24.5, construction: 7.5, healthcare: 4.0, agriculture: 5.5, transport: 6.9),
            new[] { "INDUSTRIAL_ROBOTICS", "PRECISION_CNC", "AI_AUTOMATION", "CLOUD_CYBER", "AGRITECH_PRECISION", "SMART_COLD_LOGISTICS", "EV_BATTERY_STORAGE" }),

        new("UA", "Ukraine", "Ukraine", "REG-EURASIA", 50.45, 30.52, 37_000_000, 603_628, "UAH",
            "Vựa ngũ cốc lớn châu Âu với thế mạnh công nghệ thông tin gia công, luyện kim và tái thiết hạ tầng.",
            195, 3.6,
            Sec(services: 27.0, economy: 9.0, industry: 14.0, science: 9.0, energy: 8.5, construction: 13.5, healthcare: 5.0, agriculture: 14.0),
            new[] { "AGRITECH_PRECISION", "INFRASTRUCTURE_HIGHWAY", "CLOUD_CYBER", "GREEN_MATERIALS" }),

        new("PL", "Ba Lan", "Poland", "REG-EU", 52.23, 21.01, 36_800_000, 312_696, "PLN",
            "Trung tâm chế tạo, logistics cửa ngõ Đông Âu và trung tâm R&D phần mềm tăng trưởng nhanh nhất EU.",
            915, 3.4,
            Sec(services: 31.0, economy: 12.0, industry: 22.5, science: 9.0, energy: 6.5, construction: 8.5, healthcare: 6.0, agriculture: 4.5, transport: 7.5),
            new[] { "SMART_COLD_LOGISTICS", "INDUSTRIAL_ROBOTICS", "EV_BATTERY_STORAGE", "CLOUD_CYBER" }),

        new("KZ", "Kazakhstan", "Kazakhstan", "REG-EURASIA", 51.16, 71.47, 20_000_000, 2_724_900, "KZT",
            "Đầu mối Hành lang Trung tâm (Middle Corridor) Á-Âu, cường quốc uranium, dầu khí và fintech Trung Á.",
            295, 4.6,
            Sec(services: 25.0, economy: 11.0, industry: 16.5, science: 4.5, energy: 23.0, construction: 9.0, healthcare: 4.0, agriculture: 7.0, transport: 7.8),
            new[] { "SMART_COLD_LOGISTICS", "FINTECH", "INFRASTRUCTURE_HIGHWAY", "CARBON_CREDITS" }),

        new("TR", "Thổ Nhĩ Kỳ", "Turkey", "REG-EURASIA", 39.93, 32.86, 85_300_000, 783_562, "TRY",
            "Cầu nối công nghiệp - hàng không - thương mại chiến lược giữa Châu Âu, Nga và Trung Đông.",
            1340, 3.5,
            Sec(services: 29.0, economy: 11.5, industry: 22.0, science: 6.5, energy: 6.5, construction: 9.5, healthcare: 6.0, agriculture: 9.0, transport: 7.4),
            new[] { "PRECISION_CNC", "EXPERIENCE_TOURISM", "SMART_COLD_LOGISTICS", "CROSSBORDER_ECOM" }),

        // Tây & Bắc Âu (REG-EU)
        new("IT", "Ý", "Italy", "REG-EU", 41.90, 12.50, 58_900_000, 301_340, "EUR",
            "Cường quốc cơ khí chính xác, thời trang cao cấp, dược phẩm và du lịch di sản Địa Trung Hải.",
            2420, 1.4,
            Sec(services: 33.5, economy: 12.5, industry: 19.5, science: 7.5, energy: 5.0, construction: 7.0, healthcare: 9.5, agriculture: 5.5),
            new[] { "PRECISION_CNC", "EXPERIENCE_TOURISM", "BIOPHARMA", "SOLAR_WIND" }),

        new("ES", "Tây Ban Nha", "Spain", "REG-EU", 40.42, -3.70, 48_600_000, 505_990, "EUR",
            "Đầu tàu năng lượng mặt trời - gió châu Âu, du lịch MICE và viễn thông Mỹ Latinh.",
            1790, 2.3,
            Sec(services: 37.5, economy: 12.5, industry: 13.0, science: 7.5, energy: 7.5, construction: 7.5, healthcare: 9.0, agriculture: 5.5),
            new[] { "EXPERIENCE_TOURISM", "SOLAR_WIND", "DIGITAL_BANKING", "AGRITECH_PRECISION" }),

        new("NL", "Hà Lan", "Netherlands", "REG-EU", 52.37, 4.90, 17_900_000, 41_543, "EUR",
            "Cửa ngõ cảng Rotterdam, thủ phủ thiết bị quang khắc bán dẫn (ASML) và nông nghiệp công nghệ cao.",
            1220, 1.9,
            Sec(services: 36.0, economy: 15.0, industry: 12.5, science: 14.5, energy: 5.5, construction: 5.0, healthcare: 7.5, agriculture: 4.0, transport: 9.8),
            new[] { "SEMICONDUCTOR", "AGRITECH_PRECISION", "SMART_COLD_LOGISTICS", "FINTECH" }),

        new("CH", "Thụy Sĩ", "Switzerland", "REG-EU", 46.95, 7.45, 8_900_000, 41_285, "CHF",
            "Trung tâm quản lý gia sản toàn cầu, dược phẩm sinh học hàng đầu và đổi mới Web3 Crypto Valley.",
            940, 1.7,
            Sec(services: 34.0, economy: 21.0, industry: 14.0, science: 12.5, energy: 3.5, construction: 4.5, healthcare: 9.0, agriculture: 1.5),
            new[] { "BIOPHARMA", "DIGITAL_BANKING", "CRYPTO_WEB3", "MEDTECH_DEVICES" }),

        new("SE", "Thụy Điển", "Sweden", "REG-EU", 59.33, 18.07, 10_600_000, 450_295, "SEK",
            "Trung tâm đổi mới công nghệ Bắc Âu, thép xanh không hóa thạch, viễn thông và tự động hóa.",
            640, 2.2,
            Sec(services: 33.0, economy: 13.0, industry: 17.0, science: 15.0, energy: 7.0, construction: 5.0, healthcare: 8.5, agriculture: 1.5),
            new[] { "GREEN_MATERIALS", "AI_AUTOMATION", "CLOUD_CYBER", "EV_BATTERY_STORAGE" }),

        new("NO", "Na Uy", "Norway", "REG-EU", 59.91, 10.75, 5_550_000, 385_207, "NOK",
            "Nhà cung cấp khí đốt sạch & thủy điện hàng đầu Tây Âu, dẫn đầu xe điện và nuôi trồng hải sản biển lạnh.",
            510, 2.0,
            Sec(services: 26.5, economy: 13.5, industry: 10.0, science: 7.5, energy: 26.0, construction: 5.5, healthcare: 7.0, agriculture: 4.0),
            new[] { "SOLAR_WIND", "EV_BATTERY_STORAGE", "SEAFOOD_EXPORT", "CARBON_CREDITS" }),

        // Đông Á & Châu Đại Dương
        new("TW", "Đài Loan", "Taiwan", "REG-EA", 25.03, 121.57, 23_400_000, 36_197, "TWD",
            "Trái tim đúc chip bán dẫn tiên tiến (<3nm) và sản xuất máy chủ AI toàn cầu.",
            820, 3.8,
            Sec(services: 26.0, economy: 11.5, industry: 26.5, science: 21.0, energy: 4.0, construction: 4.0, healthcare: 5.0, agriculture: 2.0),
            new[] { "SEMICONDUCTOR", "AI_AUTOMATION", "CLOUD_CYBER", "INDUSTRIAL_ROBOTICS" }),

        new("NZ", "New Zealand", "New Zealand", "REG-EA", -41.29, 174.78, 5_300_000, 268_021, "NZD",
            "Nền kinh tế nông nghiệp sữa - thủy sản công nghệ cao, năng lượng địa nhiệt và du lịch sinh thái.",
            268, 2.4,
            Sec(services: 35.0, economy: 13.0, industry: 10.0, science: 7.5, energy: 7.0, construction: 6.5, healthcare: 8.0, agriculture: 13.0),
            new[] { "AGRITECH_PRECISION", "EXPERIENCE_TOURISM", "SOLAR_WIND", "SEAFOOD_EXPORT" }),

        // Đông Nam Á (REG-SEA)
        new("MY", "Malaysia", "Malaysia", "REG-SEA", 3.14, 101.69, 34_500_000, 330_803, "MYR",
            "Trung tâm đóng gói kiểm thử chip bán dẫn (ATP) lớn thứ 6 thế giới và cụm Data Center Johor-Singapore.",
            465, 4.7,
            Sec(services: 29.0, economy: 11.5, industry: 22.5, science: 11.0, energy: 7.5, construction: 7.0, healthcare: 4.5, agriculture: 7.0, transport: 8.2),
            new[] { "SEMICONDUCTOR", "CLOUD_CYBER", "INDUSTRIAL_PARKS", "SOLAR_WIND" }),

        new("PH", "Philippines", "Philippines", "REG-SEA", 14.60, 120.98, 117_000_000, 300_000, "PHP",
            "Cường quốc dịch vụ thuê ngoài quy trình kinh doanh (BPO), kiều hối tiêu dùng và niken xe điện.",
            495, 5.9,
            Sec(services: 36.5, economy: 12.0, industry: 15.0, science: 8.5, energy: 5.5, construction: 8.5, healthcare: 5.0, agriculture: 9.0),
            new[] { "CROSSBORDER_ECOM", "CLOUD_CYBER", "FINTECH", "INFRASTRUCTURE_HIGHWAY" }),

        // Nam Á & Trung Đông (REG-SAME)
        new("SA", "Ả Rập Xê Út", "Saudi Arabia", "REG-SAME", 24.71, 46.67, 37_200_000, 2_149_690, "SAR",
            "Siêu cường năng lượng đang thực thi Vision 2030: xây dựng siêu đô thị, AI chủ quyền và du lịch Biển Đỏ.",
            1180, 4.1,
            Sec(services: 21.0, economy: 12.5, industry: 10.5, science: 5.5, energy: 33.5, construction: 12.0, healthcare: 3.5, agriculture: 1.5),
            new[] { "SMART_URBAN", "SOLAR_WIND", "INFRASTRUCTURE_HIGHWAY", "AI_AUTOMATION", "EXPERIENCE_TOURISM" }),

        new("IL", "Israel", "Israel", "REG-SAME", 31.77, 35.21, 9_800_000, 22_072, "ILS",
            "Quốc gia khởi nghiệp dẫn đầu thế giới về an ninh mạng, chip AI, công nghệ y tế và tưới tiêu chính xác.",
            555, 3.2,
            Sec(services: 32.0, economy: 15.0, industry: 12.0, science: 21.5, energy: 4.0, construction: 5.0, healthcare: 8.0, agriculture: 2.5),
            new[] { "CLOUD_CYBER", "AI_AUTOMATION", "MEDTECH_DEVICES", "AGRITECH_PRECISION" }),

        new("QA", "Qatar", "Qatar", "REG-SAME", 25.29, 51.53, 2_950_000, 11_586, "QAR",
            "Nhà xuất khẩu LNG hàng đầu thế giới với quỹ đầu tư quốc gia QIA và hàng không trung chuyển.",
            235, 3.8,
            Sec(services: 24.0, economy: 14.0, industry: 9.5, science: 5.0, energy: 35.5, construction: 8.0, healthcare: 3.0, agriculture: 1.0),
            new[] { "SMART_COLD_LOGISTICS", "DIGITAL_BANKING", "SOLAR_WIND", "SMART_URBAN" }),

        new("PK", "Pakistan", "Pakistan", "REG-SAME", 33.68, 73.05, 245_000_000, 881_913, "PKR",
            "Thị trường dân số trẻ lớn thứ 5 thế giới, xuất khẩu dệt may, nông sản và dịch vụ freelancer CNTT.",
            385, 3.5,
            Sec(services: 28.0, economy: 9.5, industry: 16.5, science: 5.0, energy: 6.5, construction: 7.5, healthcare: 4.5, agriculture: 22.5),
            new[] { "FINTECH", "AGRITECH_PRECISION", "CROSSBORDER_ECOM", "SOLAR_WIND" }),

        new("BD", "Bangladesh", "Bangladesh", "REG-SAME", 23.81, 90.41, 173_000_000, 148_460, "BDT",
            "Công xưởng dệt may lớn thứ 2 thế giới đang mở rộng nhanh hạ tầng cảng biển và thanh toán di động.",
            485, 5.8,
            Sec(services: 27.5, economy: 10.0, industry: 24.5, science: 5.0, energy: 5.5, construction: 9.5, healthcare: 4.5, agriculture: 13.5),
            new[] { "FINTECH", "INDUSTRIAL_PARKS", "INFRASTRUCTURE_HIGHWAY", "CROSSBORDER_ECOM" }),

        // Châu Mỹ (REG-NA & REG-LAF)
        new("CA", "Canada", "Canada", "REG-NA", 45.42, -75.70, 41_000_000, 9_984_670, "CAD",
            "Cường quốc tài nguyên sạch, AI học sâu (Toronto/Montreal), thủy điện, kali và dịch vụ tài chính.",
            2280, 2.1,
            Sec(services: 34.5, economy: 15.5, industry: 11.5, science: 11.0, energy: 10.5, construction: 6.5, healthcare: 7.5, agriculture: 3.0),
            new[] { "AI_AUTOMATION", "CARBON_CREDITS", "EV_BATTERY_STORAGE", "DIGITAL_BANKING" }),

        new("MX", "Mexico", "Mexico", "REG-NA", 19.43, -99.13, 130_000_000, 1_964_375, "MXN",
            "Ngôi sao nearshoring số 1 Bắc Mỹ: sản xuất ô tô điện, điện tử và chuỗi cung ứng xuất khẩu vào Hoa Kỳ.",
            1920, 2.7,
            Sec(services: 30.0, economy: 11.5, industry: 24.5, science: 6.5, energy: 6.0, construction: 8.5, healthcare: 5.5, agriculture: 7.5),
            new[] { "INDUSTRIAL_PARKS", "INDUSTRIAL_ROBOTICS", "PRECISION_CNC", "SMART_COLD_LOGISTICS" }),

        new("AR", "Argentina", "Argentina", "REG-LAF", -34.60, -58.38, 46_200_000, 2_780_400, "ARS",
            "Cường quốc nông nghiệp đậu tương - thịt bò, tam giác Lithium và trung tâm kỹ sư phần mềm Nam Mỹ.",
            610, 3.9,
            Sec(services: 29.5, economy: 10.5, industry: 15.0, science: 8.5, energy: 9.5, construction: 6.0, healthcare: 6.5, agriculture: 14.5),
            new[] { "AGRITECH_PRECISION", "EV_BATTERY_STORAGE", "CRYPTO_WEB3", "AI_AUTOMATION" }),

        new("CL", "Chile", "Chile", "REG-LAF", -33.45, -70.67, 19_700_000, 756_102, "CLP",
            "Nhà sản xuất đồng số 1 và lithium lớn thứ 2 thế giới — mắt xích không thể thiếu của chuyển đổi xanh.",
            350, 2.6,
            Sec(services: 30.0, economy: 12.0, industry: 19.0, science: 6.5, energy: 11.0, construction: 7.5, healthcare: 6.0, agriculture: 8.0),
            new[] { "EV_BATTERY_STORAGE", "SOLAR_WIND", "CARBON_CREDITS", "SEAFOOD_EXPORT" }),

        new("CO", "Colombia", "Colombia", "REG-LAF", 4.71, -74.07, 52_500_000, 1_141_748, "COP",
            "Cửa ngõ thương mại Thái Bình Dương - Caribe của Nam Mỹ, nông sản đặc sản và trung tâm dịch vụ số.",
            405, 3.1,
            Sec(services: 32.0, economy: 11.5, industry: 14.0, science: 6.0, energy: 11.5, construction: 8.0, healthcare: 6.0, agriculture: 11.0),
            new[] { "FINTECH", "EXPERIENCE_TOURISM", "SOLAR_WIND", "AGRITECH_PRECISION" }),

        // Châu Phi (REG-LAF)
        new("ZA", "Nam Phi", "South Africa", "REG-LAF", -25.75, 28.19, 62_000_000, 1_221_037, "ZAR",
            "Trung tâm tài chính Johannesburg, khai khoáng bạch kim/mangan và cửa ngõ công nghiệp miền Nam châu Phi.",
            415, 1.9,
            Sec(services: 32.0, economy: 15.0, industry: 18.0, science: 6.5, energy: 9.0, construction: 6.5, healthcare: 6.5, agriculture: 6.5),
            new[] { "FINTECH", "SOLAR_WIND", "CARBON_CREDITS", "SMART_COLD_LOGISTICS" }),

        new("NG", "Nigeria", "Nigeria", "REG-LAF", 9.08, 7.40, 228_000_000, 923_768, "NGN",
            "Nền kinh tế đông dân nhất châu Phi: dầu khí tinh chế Dangote, fintech thanh toán Lagos và nông nghiệp.",
            370, 3.4,
            Sec(services: 26.0, economy: 11.0, industry: 13.0, science: 5.5, energy: 16.5, construction: 7.0, healthcare: 3.5, agriculture: 17.5),
            new[] { "FINTECH", "CRYPTO_WEB3", "SOLAR_WIND", "AGRITECH_PRECISION" }),

        new("KE", "Kenya", "Kenya", "REG-LAF", -1.29, 36.82, 56_000_000, 580_367, "KES",
            "Thung lũng Silicon Savannah của Đông Phi: dẫn đầu fintech M-Pesa, điện địa nhiệt và xuất khẩu nông sản.",
            125, 5.1,
            Sec(services: 31.0, economy: 11.5, industry: 11.0, science: 7.5, energy: 8.5, construction: 7.5, healthcare: 4.5, agriculture: 18.5),
            new[] { "FINTECH", "SOLAR_WIND", "AGRITECH_PRECISION", "CARBON_CREDITS" }),

        new("MA", "Ma-rốc", "Morocco", "REG-LAF", 34.02, -6.84, 38_000_000, 710_850, "MAD",
            "Trung tâm sản xuất ô tô xuất khẩu sang EU, trữ lượng photphat lớn nhất thế giới và điện mặt trời Sahara.",
            158, 3.7,
            Sec(services: 29.0, economy: 10.5, industry: 21.0, science: 6.0, energy: 8.5, construction: 8.0, healthcare: 5.0, agriculture: 12.0),
            new[] { "INDUSTRIAL_PARKS", "SOLAR_WIND", "PRECISION_CNC", "EXPERIENCE_TOURISM" }),

        new("ET", "Ethiopia", "Ethiopia", "REG-LAF", 9.03, 38.74, 129_000_000, 1_104_300, "ETB",
            "Trung tâm hàng không Ethiopian Airlines, thủy điện sông Nile Xanh và đô thị hóa nhanh Đông Phi.",
            165, 6.2,
            Sec(services: 25.0, economy: 8.5, industry: 13.5, science: 4.0, energy: 7.5, construction: 12.5, healthcare: 4.0, agriculture: 25.0),
            new[] { "INFRASTRUCTURE_HIGHWAY", "SOLAR_WIND", "AGRITECH_PRECISION", "SMART_COLD_LOGISTICS" })
    };

    private static Dictionary<string, CountrySpec> BuildAllEconomyProfiles()
    {
        var dict = new Dictionary<string, CountrySpec>(StringComparer.OrdinalIgnoreCase);

        // WORLD + 16 quốc gia nền tảng đã seed sẵn trong MacroSeeder
        var baseProfiles = new[]
        {
            new CountrySpec("WORLD", "Toàn cầu", "Global World", "", 22.0, 20.0, 8_160_000_000, 148_940_000, "USD", "",
                115_000, 3.2,
                Sec(services: 31.5, economy: 14.5, industry: 17.5, science: 11.0, energy: 7.5, construction: 7.0, healthcare: 6.5, agriculture: 4.5, transport: 6.6),
                new[] { "AI_AUTOMATION", "SEMICONDUCTOR", "SOLAR_WIND", "EV_BATTERY_STORAGE", "CLOUD_CYBER", "FINTECH", "BIOPHARMA", "SMART_COLD_LOGISTICS" }),

            new CountrySpec("US", "Hoa Kỳ", "United States", "REG-NA", 38.9, -77.04, 336_000_000, 9_833_517, "USD", "",
                30_200, 2.5,
                Sec(services: 34.0, economy: 20.0, industry: 8.5, science: 16.5, energy: 3.5, construction: 4.5, healthcare: 11.5, agriculture: 1.5, transport: 5.9),
                new[] { "AI_AUTOMATION", "CLOUD_CYBER", "SEMICONDUCTOR", "BIOPHARMA", "FINTECH", "CRYPTO_WEB3" }),

            new CountrySpec("CN", "Trung Quốc", "China", "REG-EA", 39.9, 116.4, 1_409_000_000, 9_596_961, "CNY", "",
                19_500, 4.6,
                Sec(services: 24.5, economy: 11.0, industry: 26.5, science: 13.5, energy: 5.5, construction: 9.0, healthcare: 4.0, agriculture: 6.0, transport: 6.8),
                new[] { "EV_BATTERY_STORAGE", "INDUSTRIAL_ROBOTICS", "SOLAR_WIND", "AI_AUTOMATION", "CROSSBORDER_ECOM" }),

            new CountrySpec("DE", "Đức", "Germany", "REG-EU", 52.52, 13.40, 84_500_000, 357_588, "EUR", "",
                4_750, 1.3,
                Sec(services: 28.0, economy: 12.0, industry: 23.0, science: 13.0, energy: 5.5, construction: 6.5, healthcare: 9.0, agriculture: 3.0, transport: 6.4),
                new[] { "INDUSTRIAL_ROBOTICS", "PRECISION_CNC", "GREEN_MATERIALS", "SOLAR_WIND", "MEDTECH_DEVICES" }),

            new CountrySpec("JP", "Nhật Bản", "Japan", "REG-EA", 35.68, 139.77, 124_000_000, 377_975, "JPY", "",
                4_350, 1.2,
                Sec(services: 31.0, economy: 13.0, industry: 21.0, science: 13.5, energy: 4.5, construction: 5.5, healthcare: 9.5, agriculture: 2.0, transport: 5.8),
                new[] { "INDUSTRIAL_ROBOTICS", "SEMICONDUCTOR", "ELDERLY_CARE", "MEDTECH_DEVICES", "PRECISION_CNC" }),

            new CountrySpec("IN", "Ấn Độ", "India", "REG-SAME", 28.61, 77.21, 1_440_000_000, 3_287_263, "INR", "",
                4_280, 6.6,
                Sec(services: 29.5, economy: 11.5, industry: 16.5, science: 10.5, energy: 6.0, construction: 8.5, healthcare: 4.5, agriculture: 13.0, transport: 6.4),
                new[] { "CLOUD_CYBER", "FINTECH", "INFRASTRUCTURE_HIGHWAY", "BIOPHARMA", "SOLAR_WIND" }),

            new CountrySpec("GB", "Vương quốc Anh", "United Kingdom", "REG-EU", 51.51, -0.13, 68_000_000, 242_495, "GBP", "",
                3_680, 1.7,
                Sec(services: 38.0, economy: 21.5, industry: 9.5, science: 12.0, energy: 4.5, construction: 4.5, healthcare: 8.5, agriculture: 1.5, transport: 5.8),
                new[] { "FINTECH", "DIGITAL_BANKING", "BIOPHARMA", "SOLAR_WIND", "AI_AUTOMATION" }),

            new CountrySpec("FR", "Pháp", "France", "REG-EU", 48.85, 2.35, 68_200_000, 551_695, "EUR", "",
                3_280, 1.5,
                Sec(services: 35.5, economy: 14.0, industry: 13.5, science: 11.5, energy: 7.5, construction: 6.0, healthcare: 9.0, agriculture: 3.0, transport: 5.7),
                new[] { "EXPERIENCE_TOURISM", "PRECISION_CNC", "BIOPHARMA", "AI_AUTOMATION" }),

            new CountrySpec("BR", "Brazil", "Brazil", "REG-LAF", -15.79, -47.88, 216_000_000, 8_515_767, "BRL", "",
                2_350, 2.4,
                Sec(services: 31.0, economy: 12.0, industry: 15.0, science: 6.0, energy: 9.0, construction: 6.5, healthcare: 6.0, agriculture: 14.5, transport: 5.6),
                new[] { "AGRITECH_PRECISION", "CARBON_CREDITS", "FINTECH", "SOLAR_WIND" }),

            new CountrySpec("KR", "Hàn Quốc", "South Korea", "REG-EA", 37.56, 126.97, 51_700_000, 100_210, "KRW", "",
                1_860, 2.3,
                Sec(services: 28.0, economy: 11.5, industry: 25.5, science: 16.5, energy: 4.5, construction: 6.0, healthcare: 6.0, agriculture: 2.0, transport: 6.6),
                new[] { "SEMICONDUCTOR", "EV_BATTERY_STORAGE", "INDUSTRIAL_ROBOTICS", "AI_AUTOMATION" }),

            new CountrySpec("AU", "Úc", "Australia", "REG-SEA", -33.86, 151.21, 26_800_000, 7_692_024, "AUD", "",
                1_820, 2.2,
                Sec(services: 34.0, economy: 14.5, industry: 12.5, science: 8.5, energy: 12.5, construction: 7.0, healthcare: 7.0, agriculture: 4.0, transport: 6.2),
                new[] { "SOLAR_WIND", "EDTECH", "CARBON_CREDITS", "EV_BATTERY_STORAGE" }),

            new CountrySpec("ID", "Indonesia", "Indonesia", "REG-SEA", -6.20, 106.85, 279_000_000, 1_904_569, "IDR", "",
                1_520, 5.1,
                Sec(services: 26.5, economy: 10.5, industry: 21.0, science: 5.5, energy: 10.5, construction: 9.5, healthcare: 4.5, agriculture: 12.0, transport: 6.5),
                new[] { "EV_BATTERY_STORAGE", "CROSSBORDER_ECOM", "FINTECH", "INFRASTRUCTURE_HIGHWAY" }),

            new CountrySpec("AE", "UAE", "United Arab Emirates", "REG-SAME", 25.20, 55.27, 10_200_000, 83_600, "AED", "",
                560, 4.4,
                Sec(services: 31.0, economy: 16.5, industry: 9.5, science: 8.0, energy: 21.0, construction: 9.0, healthcare: 4.0, agriculture: 1.0, transport: 9.5),
                new[] { "SMART_COLD_LOGISTICS", "EXPERIENCE_TOURISM", "CRYPTO_WEB3", "AI_AUTOMATION", "SOLAR_WIND" }),

            new CountrySpec("TH", "Thái Lan", "Thailand", "REG-SEA", 13.75, 100.50, 71_800_000, 513_120, "THB", "",
                545, 3.0,
                Sec(services: 32.0, economy: 11.0, industry: 23.0, science: 6.5, energy: 5.5, construction: 6.0, healthcare: 6.5, agriculture: 9.5, transport: 6.8),
                new[] { "EXPERIENCE_TOURISM", "EV_BATTERY_STORAGE", "AGRITECH_PRECISION", "MEDTECH_DEVICES" }),

            new CountrySpec("SG", "Singapore", "Singapore", "REG-SEA", 1.35, 103.82, 6_000_000, 734, "SGD", "",
                540, 2.8,
                Sec(services: 38.0, economy: 24.0, industry: 12.5, science: 13.0, energy: 3.0, construction: 4.0, healthcare: 5.0, agriculture: 0.5, transport: 11.5),
                new[] { "FINTECH", "SMART_COLD_LOGISTICS", "DIGITAL_BANKING", "CRYPTO_WEB3", "CLOUD_CYBER" }),

            new CountrySpec("VN", "Việt Nam", "Vietnam", "REG-SEA", 16.05, 107.8, 101_000_000, 331_212, "VND", "",
                506, 6.7,
                Sec(services: 26.0, economy: 10.5, industry: 24.5, science: 7.5, energy: 6.0, construction: 9.0, healthcare: 5.0, agriculture: 11.5, transport: 7.4),
                new[] { "SEMICONDUCTOR", "INDUSTRIAL_PARKS", "INFRASTRUCTURE_HIGHWAY", "SMART_COLD_LOGISTICS", "AI_AUTOMATION", "SEAFOOD_EXPORT" }),

            new CountrySpec("EG", "Ai Cập", "Egypt", "REG-LAF", 30.04, 31.23, 113_000_000, 1_002_450, "EGP", "",
                390, 4.1,
                Sec(services: 29.0, economy: 10.0, industry: 16.0, science: 5.0, energy: 11.5, construction: 10.5, healthcare: 4.5, agriculture: 13.5, transport: 8.4),
                new[] { "SMART_COLD_LOGISTICS", "SOLAR_WIND", "EXPERIENCE_TOURISM", "INFRASTRUCTURE_HIGHWAY" })
        };

        foreach (var p in baseProfiles)
        {
            dict[p.Code] = p;
        }
        foreach (var c in BuildCountrySpecs())
        {
            dict[c.Code] = c;
        }

        return dict;
    }

    private static Dictionary<string, double> Sec(
        double services,
        double economy,
        double industry,
        double science,
        double energy,
        double construction,
        double healthcare,
        double agriculture,
        double transport = 6.0)
    {
        double adjTransport = Math.Round(Math.Clamp(transport, 3.0, Math.Max(3.0, services - 8.0)), 1);
        double adjServices = Math.Round(services - adjTransport, 1);
        return new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["SERVICES"] = adjServices,
            ["ECONOMY"] = economy,
            ["INDUSTRY"] = industry,
            ["SCIENCE"] = science,
            ["TRANSPORT"] = adjTransport,
            ["ENERGY"] = energy,
            ["CONSTRUCTION"] = construction,
            ["HEALTHCARE"] = healthcare,
            ["AGRICULTURE"] = agriculture
        };
    }

    private static List<IndustryTransition> BuildGlobalTransitions() => new()
    {
        // === LIÊN BANG NGA (RU) — 4 GIAI ĐOẠN RÕ NÉT ===
        new()
        {
            GeoCode = "RU",
            FromYear = 1928,
            ToYear = 1991,
            FromSectorCode = "AGRICULTURE",
            FromSubIndustryCode = "AGRITECH_PRECISION",
            FromIndustryName = "Nông nghiệp Tự cung & Thủ công Tiền công nghiệp",
            ToSectorCode = "INDUSTRY",
            ToSubIndustryCode = "PRECISION_CNC",
            ToIndustryName = "Công nghiệp nặng Xô Viết, Luyện kim & Hàng không Vũ trụ",
            SubstitutionType = "Định hướng chính sách",
            CapitalShiftPct = 78,
            WorkforceShiftPct = 58,
            Mechanism = "Công nghiệp hóa tập trung kế hoạch hóa biến nền kinh tế nông nghiệp thành cường quốc thép, điện lực GOELRO, máy móc nặng và không gian.",
            EvidenceTitle = "Maddison Project & World Bank — Russia Structural Transformation",
            EvidenceUrl = "https://www.worldbank.org/en/country/russia",
            FutureActionAdvice = "Bài học lịch sử về đầu tư hạ tầng điện nền và công nghiệp nặng làm bệ đỡ cho sản xuất tự chủ.",
            ModernAnalog = "Tái công nghiệp hóa tự chủ chuỗi cung ứng cơ khí - năng lượng giai đoạn 2022–2030."
        },
        new()
        {
            GeoCode = "RU",
            FromYear = 1991,
            ToYear = 2021,
            FromSectorCode = "INDUSTRY",
            FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Công nghiệp Kế hoạch hóa Đóng kín",
            ToSectorCode = "ENERGY",
            ToSubIndustryCode = "SOLAR_WIND",
            ToIndustryName = "Dầu khí, Kim loại & Đường ống Năng lượng hướng EU",
            SubstitutionType = "Chuyển dịch chuỗi cung ứng",
            CapitalShiftPct = 66,
            WorkforceShiftPct = 34,
            Mechanism = "Tích hợp thị trường hàng hóa toàn cầu: xuất khẩu dầu thô, khí đốt Nord Stream, niken/palladium sang Tây Âu để đổi lấy thiết bị công nghệ và tài chính.",
            EvidenceTitle = "IEA Energy Profile — Russian Federation",
            EvidenceUrl = "https://www.iea.org/countries/russia",
            FutureActionAdvice = "Phụ thuộc quá mức vào một thị trường đầu ra tạo rủi ro địa chính trị lớn khi đứt gãy hành lang.",
            ModernAnalog = "Đa dạng hóa khách hàng năng lượng sang châu Á và phát triển chế biến sâu hóa dầu."
        },
        new()
        {
            GeoCode = "RU",
            FromYear = 2022,
            ToYear = 2026,
            FromSectorCode = "ECONOMY",
            FromSubIndustryCode = "DIGITAL_BANKING",
            FromIndustryName = "Chuỗi cung ứng & Thanh toán SWIFT hướng Phương Tây",
            ToSectorCode = "SCIENCE",
            ToSubIndustryCode = "CLOUD_CYBER",
            ToIndustryName = "Tái định tuyến Năng lượng sang Trung Quốc/Ấn Độ, Phần mềm Nội địa & SPFS",
            SubstitutionType = "Định hướng chính sách",
            CapitalShiftPct = 82,
            WorkforceShiftPct = 42,
            Mechanism = "Dầu thô Urals & khí đốt chuyển hướng sang Trung Quốc, Ấn Độ, Thổ Nhĩ Kỳ; thanh toán chuyển sang Nhân dân tệ/Rúp/SPFS; ngân sách thúc đẩy công nghiệp cơ khí nội địa & phần mềm chủ quyền.",
            EvidenceTitle = "IMF World Economic Outlook — Russia & Eurasia Re-routing",
            EvidenceUrl = "https://www.imf.org/en/Countries/RUS",
            FutureActionAdvice = "Theo dõi hành lang thương mại Á-Âu (Power of Siberia, INSTC) và xu hướng nội địa hóa phần mềm doanh nghiệp.",
            ModernAnalog = "Thúc đẩy thanh toán đa tiền tệ và hạ tầng dữ liệu tự chủ khu vực Á-Âu."
        },
        new()
        {
            GeoCode = "RU",
            FromYear = 2027,
            ToYear = 2036,
            FromSectorCode = "ENERGY",
            FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Xuất khẩu Dầu thô Nguyên chất Truyền thống",
            ToSectorCode = "SCIENCE",
            ToSubIndustryCode = "AI_AUTOMATION",
            ToIndustryName = "Kinh tế Á-Âu hướng Đông, Hạt nhân Dân dụng SMR & AI Chủ quyền",
            SubstitutionType = "Thay thế công nghệ",
            CapitalShiftPct = 71,
            WorkforceShiftPct = 39,
            Mechanism = "Kết hợp năng lượng giá cạnh tranh (LNG Bắc Cực, điện hạt nhân SMR) với lực lượng kỹ sư toán-tin cho cụm tính toán AI, robot công nghiệp và nông nghiệp xuất khẩu ngũ cốc.",
            EvidenceTitle = "World Nuclear Association — Small Modular Reactors & Eurasia Outlook",
            EvidenceUrl = "https://www.world-nuclear.org/information-library/nuclear-fuel-cycle/nuclear-power-reactors/small-nuclear-power-reactors.aspx",
            FutureActionAdvice = "Chú ý chuỗi cung ứng điện hạt nhân mô-đun nhỏ (SMR), phân bón kali và tuyến vận tải biển Bắc Cực.",
            ModernAnalog = "Cộng hưởng điện nền hạt nhân sạch với cụm trung tâm dữ liệu AI."
        },

        // === CÁC QUỐC GIA TRỌNG ĐIỂM KHÁC ===
        new()
        {
            GeoCode = "WORLD", FromYear = 2022, ToYear = 2036, FromSectorCode = "ENERGY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Nhiệt điện Than & Động cơ Đốt trong (ICE)", ToSectorCode = "ENERGY", ToSubIndustryCode = "EV_BATTERY_STORAGE",
            ToIndustryName = "Điện tái tạo, Lưu trữ BESS & Hệ sinh thái Xe điện", SubstitutionType = "Chuyển đổi xanh",
            CapitalShiftPct = 76, WorkforceShiftPct = 44,
            Mechanism = "Chi phí pin LFP và điện mặt trời giảm mạnh kéo theo đầu tư lưới điện thông minh và điện hóa giao thông toàn cầu.",
            EvidenceTitle = "IEA World Energy Outlook", EvidenceUrl = "https://www.iea.org/reports/world-energy-outlook-2024",
            FutureActionAdvice = "Tập trung chuỗi giá trị lưu trữ năng lượng (BESS), khoáng sản pin và linh kiện điện lực.",
            ModernAnalog = "Thay thế hoàn toàn năng lượng hóa thạch bằng năng lượng sạch giai đoạn 2026–2036."
        },
        new()
        {
            GeoCode = "GB", FromYear = 1979, ToYear = 2026, FromSectorCode = "INDUSTRY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Khai than & Công nghiệp nặng Truyền thống", ToSectorCode = "ECONOMY", ToSubIndustryCode = "FINTECH",
            ToIndustryName = "Dịch vụ Tài chính London, Fintech & Điện gió Ngoài khơi", SubstitutionType = "Chuyển dịch chuỗi cung ứng",
            CapitalShiftPct = 81, WorkforceShiftPct = 62,
            Mechanism = "Phi công nghiệp hóa gắn với tự do hóa tài chính Big Bang 1986 và đầu tư dẫn đầu điện gió Biển Bắc.",
            EvidenceTitle = "OECD Economic Surveys — United Kingdom", EvidenceUrl = "https://www.oecd.org/en/countries/united-kingdom.html",
            FutureActionAdvice = "Đón đầu tài chính xanh (Green Finance), AI y sinh tại Oxford/Cambridge và điện gió ngoài khơi.",
            ModernAnalog = "Mô hình dịch vụ tài chính số + năng lượng sạch cho các đô thị hậu công nghiệp."
        },
        new()
        {
            GeoCode = "FR", FromYear = 2020, ToYear = 2036, FromSectorCode = "ENERGY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Công nghiệp Thâm dụng Carbon Truyền thống", ToSectorCode = "SCIENCE", ToSubIndustryCode = "AI_AUTOMATION",
            ToIndustryName = "Hàng không Xanh, Điện hạt nhân Thế hệ mới & AI Pháp", SubstitutionType = "Chuyển đổi xanh",
            CapitalShiftPct = 69, WorkforceShiftPct = 36,
            Mechanism = "Tận dụng điện nền hạt nhân phát thải thấp (70% điện quốc gia) để cấp điện cho trung tâm tính toán AI châu Âu.",
            EvidenceTitle = "IMF Country Report — France", EvidenceUrl = "https://www.imf.org/en/Countries/FRA",
            FutureActionAdvice = "Liên kết chuỗi cung ứng hàng không, dược phẩm sinh học và hạ tầng AI tiết kiệm carbon.",
            ModernAnalog = "Lợi thế điện sạch chi phí ổn định giúp thu hút Data Center."
        },
        new()
        {
            GeoCode = "TW", FromYear = 2018, ToYear = 2036, FromSectorCode = "INDUSTRY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Gia công Lắp ráp PC/Thiết bị Ngoại vi", ToSectorCode = "SCIENCE", ToSubIndustryCode = "SEMICONDUCTOR",
            ToIndustryName = "Đúc Chip Tiên tiến (<3nm), Đóng gói CoWoS & Máy chủ AI", SubstitutionType = "Thay thế công nghệ",
            CapitalShiftPct = 88, WorkforceShiftPct = 52,
            Mechanism = "Dịch chuyển lắp ráp phổ thông ra nước ngoài, tập trung vốn R&D vào bán dẫn tiên tiến và hạ tầng phần cứng AI.",
            EvidenceTitle = "World Bank & WSTS Semiconductor Outlook", EvidenceUrl = "https://www.worldbank.org/en/topic/digitaldevelopment",
            FutureActionAdvice = "Tham gia chuỗi đóng gói kiểm thử (ATP), tản nhiệt chất lỏng AI Server và vật liệu bán dẫn.",
            ModernAnalog = "Cụm công nghiệp bán dẫn Đông Á mở rộng sang ASEAN."
        },
        new()
        {
            GeoCode = "BR", FromYear = 2015, ToYear = 2036, FromSectorCode = "AGRICULTURE", FromSubIndustryCode = "AGRITECH_PRECISION",
            FromIndustryName = "Khai thác Gỗ & Canh tác Quảng canh", ToSectorCode = "ENERGY", ToSubIndustryCode = "CARBON_CREDITS",
            ToIndustryName = "Nông nghiệp Chính xác Xuất khẩu, Nhiên liệu Sinh học & Tín chỉ Carbon", SubstitutionType = "Chuyển đổi xanh",
            CapitalShiftPct = 64, WorkforceShiftPct = 38,
            Mechanism = "Ứng dụng sinh học nông nghiệp (Embrapa), mía đường ethanol và bảo tồn rừng Amazon tạo tài sản carbon.",
            EvidenceTitle = "World Bank — Brazil Economic Update", EvidenceUrl = "https://www.worldbank.org/en/country/brazil",
            FutureActionAdvice = "Cơ hội trong chuỗi cung ứng ngũ cốc không phá rừng, nhiên liệu hàng không bền vững (SAF) và fintech Pix.",
            ModernAnalog = "Kết hợp fintech đại chúng (Pix) với nông nghiệp carbon thấp."
        },
        new()
        {
            GeoCode = "SA", FromYear = 2016, ToYear = 2036, FromSectorCode = "ENERGY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Khai thác Dầu thô Đơn thuần", ToSectorCode = "CONSTRUCTION", ToSubIndustryCode = "SMART_URBAN",
            ToIndustryName = "Vision 2030: Siêu Đô thị Thông minh, Năng lượng Mặt trời & Du lịch", SubstitutionType = "Định hướng chính sách",
            CapitalShiftPct = 79, WorkforceShiftPct = 48,
            Mechanism = "Quỹ PIF tái phân bổ nguồn thu dầu mỏ vào hạ tầng giải trí, cảng biển Biển Đỏ, hydro xanh và AI chủ quyền.",
            EvidenceTitle = "IMF Country Report — Saudi Arabia Vision 2030", EvidenceUrl = "https://www.imf.org/en/Countries/SAU",
            FutureActionAdvice = "Cung cấp vật liệu xây dựng xanh, giải pháp làm mát đô thị và kỹ sư chuyển đổi số.",
            ModernAnalog = "Đa dạng hóa nguồn thu quốc gia vùng Vịnh trước đỉnh nhu cầu dầu mỏ."
        },
        new()
        {
            GeoCode = "AE", FromYear = 2015, ToYear = 2036, FromSectorCode = "ENERGY", FromSubIndustryCode = "SOLAR_WIND",
            FromIndustryName = "Kinh tế Dầu mỏ Truyền thống", ToSectorCode = "SERVICES", ToSubIndustryCode = "CRYPTO_WEB3",
            ToIndustryName = "Trung tâm Tài chính, Logistics Hàng không, AI & Web3 (VARA/ADGM)", SubstitutionType = "Định hướng chính sách",
            CapitalShiftPct = 84, WorkforceShiftPct = 60,
            Mechanism = "Miễn thuế chiến lược, khung pháp lý VARA tiên phong và đầu tư G42 biến UAE thành hub tài chính - AI toàn cầu.",
            EvidenceTitle = "World Bank — UAE Economic Monitor", EvidenceUrl = "https://www.worldbank.org/en/country/gcc",
            FutureActionAdvice = "Kết nối quỹ đầu tư Trung Đông, thương mại tái xuất và dịch vụ fintech xuyên biên giới.",
            ModernAnalog = "Cửa ngõ vốn giữa Châu Á, Châu Âu và Châu Phi."
        },
        new()
        {
            GeoCode = "AU", FromYear = 2020, ToYear = 2036, FromSectorCode = "ENERGY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Xuất khẩu Than đá Thô", ToSectorCode = "ENERGY", ToSubIndustryCode = "EV_BATTERY_STORAGE",
            ToIndustryName = "Lithium Tinh chế, Hydro Xanh & Dịch vụ Giáo dục - Y tế Quốc tế", SubstitutionType = "Chuyển đổi xanh",
            CapitalShiftPct = 72, WorkforceShiftPct = 41,
            Mechanism = "Chuyển đổi chuỗi khoáng sản quan trọng (lithium, đất hiếm) phục vụ sản xuất pin toàn cầu và điện mặt trời xuất khẩu sang ASEAN.",
            EvidenceTitle = "OECD Economic Surveys — Australia", EvidenceUrl = "https://www.oecd.org/en/countries/australia.html",
            FutureActionAdvice = "Hợp tác khoáng sản xanh, giáo dục đại học số và hạ tầng truyền tải điện sạch.",
            ModernAnalog = "Nhà cung cấp khoáng sản chiến lược cho chuyển dịch năng lượng châu Á."
        },
        new()
        {
            GeoCode = "ID", FromYear = 2020, ToYear = 2036, FromSectorCode = "AGRICULTURE", FromSubIndustryCode = "AGRITECH_PRECISION",
            FromIndustryName = "Xuất khẩu Quặng thô Chưa qua Chế biến", ToSectorCode = "ENERGY", ToSubIndustryCode = "EV_BATTERY_STORAGE",
            ToIndustryName = "Tinh luyện Niken, Chuỗi Pin Xe điện & Thương mại Điện tử ASEAN", SubstitutionType = "Định hướng chính sách",
            CapitalShiftPct = 77, WorkforceShiftPct = 45,
            Mechanism = "Chính sách cấm xuất khẩu quặng niken thô buộc các tập đoàn pin toàn cầu xây nhà máy tinh luyện và tiền chất pin tại chỗ.",
            EvidenceTitle = "World Bank — Indonesia Economic Prospects", EvidenceUrl = "https://www.worldbank.org/en/country/indonesia",
            FutureActionAdvice = "Đón đầu chuỗi cung ứng pin xe điện khu vực và hạ tầng thanh toán bán lẻ 279 triệu dân.",
            ModernAnalog = "Nâng cấp từ xuất khẩu tài nguyên thô lên chế biến sâu."
        },
        new()
        {
            GeoCode = "TH", FromYear = 2021, ToYear = 2036, FromSectorCode = "INDUSTRY", FromSubIndustryCode = "PRECISION_CNC",
            FromIndustryName = "Lắp ráp Ô tô Động cơ Đốt trong (Detroit of Asia)", ToSectorCode = "ENERGY", ToSubIndustryCode = "EV_BATTERY_STORAGE",
            ToIndustryName = "Trung tâm Sản xuất Xe điện ASEAN, Y tế Du lịch & Nông nghiệp Công nghệ cao", SubstitutionType = "Thay thế công nghệ",
            CapitalShiftPct = 73, WorkforceShiftPct = 42,
            Mechanism = "Gói trợ cấp EV3.5 thu hút chuỗi cung ứng xe điện mới song song với nâng cấp y tế du lịch và kinh tế sinh học (BCG).",
            EvidenceTitle = "World Bank — Thailand Economic Monitor", EvidenceUrl = "https://www.worldbank.org/en/country/thailand",
            FutureActionAdvice = "Phát triển linh kiện xe điện, trạm sạc và dịch vụ chăm sóc sức khỏe kết hợp nghỉ dưỡng.",
            ModernAnalog = "Chuyển đổi cụm công nghiệp ô tô truyền thống sang xe điện."
        },
        new()
        {
            GeoCode = "TR", FromYear = 2018, ToYear = 2036, FromSectorCode = "INDUSTRY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Dệt may Gia công Giá rẻ", ToSectorCode = "SERVICES", ToSubIndustryCode = "SMART_COLD_LOGISTICS",
            ToIndustryName = "Hub Hàng không Istanbul, Cơ khí Quốc phòng & Sản xuất Nearshoring EU", SubstitutionType = "Chuyển dịch chuỗi cung ứng",
            CapitalShiftPct = 68, WorkforceShiftPct = 40,
            Mechanism = "Vị trí địa chiến lược biến Thổ Nhĩ Kỳ thành điểm trung chuyển năng lượng, hàng không và gia công gần bờ cho châu Âu.",
            EvidenceTitle = "OECD Economic Surveys — Türkiye", EvidenceUrl = "https://www.oecd.org/en/countries/turkiye.html",
            FutureActionAdvice = "Tận dụng dịch vụ logistics trung chuyển Biển Đen - Địa Trung Hải và linh kiện cơ khí.",
            ModernAnalog = "Điểm nút thương mại đa cực giữa EU, Nga và MENA."
        },
        new()
        {
            GeoCode = "PL", FromYear = 2015, ToYear = 2036, FromSectorCode = "AGRICULTURE", FromSubIndustryCode = "AGRITECH_PRECISION",
            FromIndustryName = "Kinh tế Than đá & Nông nghiệp Truyền thống", ToSectorCode = "INDUSTRY", ToSubIndustryCode = "INDUSTRIAL_ROBOTICS",
            ToIndustryName = "Trung tâm Chế tạo Pin EV, Logistics Đông Âu & Kỹ thuật Phần mềm EU", SubstitutionType = "Chuyển dịch chuỗi cung ứng",
            CapitalShiftPct = 74, WorkforceShiftPct = 47,
            Mechanism = "Nhận dòng vốn công nghiệp từ Tây Âu để trở thành nhà sản xuất pin lithium-ion và trung tâm dịch vụ R&D hàng đầu EU.",
            EvidenceTitle = "World Bank — Poland Economic Overview", EvidenceUrl = "https://www.worldbank.org/en/country/poland",
            FutureActionAdvice = "Đầu tư kho vận tự động hóa, tái thiết chuỗi cung ứng Đông Âu và trung tâm dữ liệu xanh.",
            ModernAnalog = "Động lực tăng trưởng mới của Liên minh Châu Âu."
        },
        new()
        {
            GeoCode = "CA", FromYear = 2020, ToYear = 2036, FromSectorCode = "ENERGY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Khai thác Dầu cát Phát thải cao", ToSectorCode = "SCIENCE", ToSubIndustryCode = "AI_AUTOMATION",
            ToIndustryName = "Khoáng sản Pin Bắc Mỹ, Thu giữ Carbon & Nghiên cứu AI", SubstitutionType = "Chuyển đổi xanh",
            CapitalShiftPct = 67, WorkforceShiftPct = 35,
            Mechanism = "Kết hợp chính sách IRA Bắc Mỹ, nguồn thủy điện sạch dồi dào và hệ sinh thái nghiên cứu AI Toronto - Montreal.",
            EvidenceTitle = "OECD Economic Surveys — Canada", EvidenceUrl = "https://www.oecd.org/en/countries/canada.html",
            FutureActionAdvice = "Chuỗi cung ứng niken/coban/kali sạch và dịch vụ điện toán AI sử dụng thủy điện không carbon.",
            ModernAnalog = "Khai khoáng chuẩn ESG gắn với hạ tầng AI Bắc Mỹ."
        },
        new()
        {
            GeoCode = "MX", FromYear = 2021, ToYear = 2036, FromSectorCode = "INDUSTRY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Lắp ráp Maquiladora Gia công Thấp", ToSectorCode = "INDUSTRY", ToSubIndustryCode = "INDUSTRIAL_ROBOTICS",
            ToIndustryName = "Công xưởng Nearshoring Công nghệ cao Bắc Mỹ (EV & Thiết bị Y tế)", SubstitutionType = "Chuyển dịch chuỗi cung ứng",
            CapitalShiftPct = 80, WorkforceShiftPct = 51,
            Mechanism = "Hiệp định USMCA thúc đẩy các tập đoàn Mỹ, châu Á và châu Âu đặt nhà máy sản xuất xe điện, bán dẫn và thiết bị công nghiệp tại Monterrey.",
            EvidenceTitle = "IMF Country Report — Mexico Nearshoring", EvidenceUrl = "https://www.imf.org/en/Countries/MEX",
            FutureActionAdvice = "Đầu tư khu công nghiệp thông minh, nước công nghiệp, điện lưới và logistics xuyên biên giới Mỹ - Mexico.",
            ModernAnalog = "Song hành cùng Việt Nam và Ba Lan trong làn sóng Nearshoring toàn cầu."
        },
        new()
        {
            GeoCode = "ZA", FromYear = 2020, ToYear = 2036, FromSectorCode = "ENERGY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Nhiệt điện Than Tập trung (Eskom)", ToSectorCode = "ENERGY", ToSubIndustryCode = "SOLAR_WIND",
            ToIndustryName = "Năng lượng Mặt trời Tư nhân, Bạch kim Hydro & Fintech Châu Phi", SubstitutionType = "Chuyển đổi xanh",
            CapitalShiftPct = 70, WorkforceShiftPct = 33,
            Mechanism = "Mở cửa thị trường phát điện tư nhân kết hợp gói tài chính chuyển đổi công bằng (JETP) và trữ lượng bạch kim cho pin nhiên liệu.",
            EvidenceTitle = "World Bank — South Africa Economic Update", EvidenceUrl = "https://www.worldbank.org/en/country/southafrica",
            FutureActionAdvice = "Cung cấp giải pháp điện mặt trời phân tán + BESS và thanh toán số cho khu vực SADC.",
            ModernAnalog = "Chuyển đổi năng lượng phân tán khắc phục nút thắt lưới điện."
        },
        new()
        {
            GeoCode = "IN", FromYear = 2016, ToYear = 2036, FromSectorCode = "AGRICULTURE", FromSubIndustryCode = "AGRITECH_PRECISION",
            FromIndustryName = "Kinh tế Tiền mặt Phân mảnh", ToSectorCode = "ECONOMY", ToSubIndustryCode = "FINTECH",
            ToIndustryName = "Hạ tầng Số India Stack (UPI), Xuất khẩu AI/IT & Chế tạo Điện tử", SubstitutionType = "Thay thế công nghệ",
            CapitalShiftPct = 85, WorkforceShiftPct = 54,
            Mechanism = "Thanh toán tức thì UPI và định danh Aadhaar đưa hơn 800 triệu người vào kinh tế số, song hành chính sách PLI thu hút sản xuất.",
            EvidenceTitle = "BIS & IMF — India Digital Public Infrastructure", EvidenceUrl = "https://www.imf.org/en/Countries/IND",
            FutureActionAdvice = "Mô hình tham chiếu hàng đầu về Hạ tầng Công Số (DPI) và xuất khẩu dịch vụ công nghệ.",
            ModernAnalog = "Bùng nổ tài chính toàn diện nhờ hạ tầng thanh toán tức thì quốc gia."
        },
        new()
        {
            GeoCode = "KR", FromYear = 2015, ToYear = 2036, FromSectorCode = "INDUSTRY", FromSubIndustryCode = "PRECISION_CNC",
            FromIndustryName = "Đóng tàu & Điện tử Tiêu dùng Phổ thông", ToSectorCode = "SCIENCE", ToSubIndustryCode = "SEMICONDUCTOR",
            ToIndustryName = "Chip Nhớ HBM cho AI, Đóng tàu LNG & Nội dung Số Toàn cầu", SubstitutionType = "Thay thế công nghệ",
            CapitalShiftPct = 83, WorkforceShiftPct = 46,
            Mechanism = "Tập trung R&D vào bộ nhớ băng thông cao (HBM), pin thể rắn và mở rộng đầu tư chuỗi sản xuất sang Việt Nam, Mỹ.",
            EvidenceTitle = "OECD Economic Surveys — Korea", EvidenceUrl = "https://www.oecd.org/en/countries/korea.html",
            FutureActionAdvice = "Chuỗi cung ứng vật liệu bán dẫn, thiết bị tự động hóa và hợp tác FDI công nghệ cao.",
            ModernAnalog = "Chuyển dịch từ sản xuất phần cứng phổ thông sang phần cứng AI lõi."
        },
        new()
        {
            GeoCode = "JP", FromYear = 2015, ToYear = 2036, FromSectorCode = "INDUSTRY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY",
            FromIndustryName = "Sản xuất Thâm dụng Lao động Nội địa", ToSectorCode = "HEALTHCARE", ToSubIndustryCode = "ELDERLY_CARE",
            ToIndustryName = "Robotics Tự động hóa, Vật liệu Bán dẫn & Kinh tế Bạc", SubstitutionType = "Thay thế công nghệ",
            CapitalShiftPct = 75, WorkforceShiftPct = 49,
            Mechanism = "Dân số già hóa thúc đẩy robot công nghiệp, thiết bị y tế AI và đầu tư nhà máy sản xuất tại Đông Nam Á.",
            EvidenceTitle = "OECD Economic Surveys — Japan", EvidenceUrl = "https://www.oecd.org/en/countries/japan.html",
            FutureActionAdvice = "Đón đầu công nghệ chăm sóc người cao tuổi, vật liệu hóa chất bán dẫn và tự động hóa.",
            ModernAnalog = "Hình mẫu thích ứng kinh tế trước già hóa dân số."
        }
    };

    private sealed record CorridorSpec(
        string Src,
        string Tgt,
        string Sector,
        string SubCode,
        double Vol2026UsdBn,
        double GrowthPct,
        string Label,
        string Narrative
    );

    private static List<CorridorSpec> BuildGlobalBilateralCorridors() => new()
    {
        // ==================== LIÊN BANG NGA (RU) — XUẤT & NHẬP CHIẾN LƯỢC ====================
        new("RU", "CN", "ENERGY", "SOLAR_WIND", 129.0, 14.2, "Nga ➔ Trung Quốc (Dầu thô & Khí đốt Power of Siberia)", "Hành lang năng lượng lục địa lớn nhất Á-Âu: dầu thô ESPO, khí đốt Power of Siberia và than luyện kim."),
        new("RU", "IN", "ENERGY", "SOLAR_WIND", 68.0, 18.5, "Nga ➔ Ấn Độ (Dầu Urals & Phân bón)", "Ấn Độ trở thành khách hàng mua dầu Urals bằng đường biển và phân bón kali/DAP hàng đầu của Nga."),
        new("RU", "TR", "ENERGY", "SOLAR_WIND", 44.0, 9.6, "Nga ➔ Thổ Nhĩ Kỳ (Khí đốt TurkStream & Lúa mì)", "Tuyến trung chuyển khí đốt qua Biển Đen và cung ứng ngũ cốc chiến lược."),
        new("RU", "AE", "ECONOMY", "FINTECH", 28.0, 21.4, "Nga ➔ UAE (Kim loại quý & Thương mại tái xuất)", "Trung tâm thanh toán đa tiền tệ, vàng, kim cương và trung chuyển hàng hóa Dubai."),
        new("RU", "KZ", "INDUSTRY", "PRECISION_CNC", 26.0, 11.2, "Nga ➔ Kazakhstan (Công nghiệp, Điện lực & Lục địa EAEU)", "Hành lang thương mại nội khối EAEU và trung chuyển hàng hóa đường sắt Trung Á."),
        new("RU", "EG", "AGRICULTURE", "AGRITECH_PRECISION", 14.0, 8.4, "Nga ➔ Ai Cập (Lúa mì & Dự án Điện hạt nhân El Dabaa)", "Cung ứng lương thực cốt lõi cho Bắc Phi kết hợp xây dựng hạ tầng điện hạt nhân."),
        new("RU", "BR", "INDUSTRY", "PRECISION_CNC", 12.5, 10.8, "Nga ➔ Brazil (Phân bón Kali & Dầu diesel)", "Đầu vào nông nghiệp trọng yếu phục vụ xuất khẩu đậu tương và cà phê Brazil."),
        new("RU", "VN", "ENERGY", "SOLAR_WIND", 6.2, 9.1, "Nga ➔ Việt Nam (Năng lượng, Cơ khí & Ngũ cốc)", "Hợp tác dầu khí Vietsovpetro, phân bón và khoa học công nghệ hạt nhân."),
        new("CN", "RU", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 112.0, 16.8, "Trung Quốc ➔ Nga (Ô tô, Máy móc & Điện tử)", "Trung Quốc thay thế nguồn cung xe hơi, máy công cụ CNC, chip và thiết bị viễn thông tại thị trường Nga."),
        new("TR", "RU", "SERVICES", "SMART_COLD_LOGISTICS", 19.0, 12.4, "Thổ Nhĩ Kỳ ➔ Nga (Hàng tiêu dùng & Logistics Biển Đen)", "Cung ứng hàng dệt may, máy móc nhẹ, rau quả và trung chuyển logistics."),
        new("IN", "RU", "HEALTHCARE", "BIOPHARMA", 11.0, 15.6, "Ấn Độ ➔ Nga (Dược phẩm, Linh kiện & Dịch vụ CNTT)", "Xuất khẩu thuốc generic, hóa chất công nghiệp và phần mềm doanh nghiệp."),
        new("KZ", "RU", "SERVICES", "SMART_COLD_LOGISTICS", 15.5, 10.2, "Kazakhstan ➔ Nga (Khoáng sản & Trung chuyển Á-Âu)", "Tuyến đường sắt xuyên biên giới kết nối chuỗi cung ứng Á-Âu."),

        // ==================== BẮC MỸ (US, CA, MX) ====================
        new("CA", "US", "ENERGY", "EV_BATTERY_STORAGE", 415.0, 5.4, "Canada ➔ Hoa Kỳ (Dầu khí, Thủy điện & Khoáng sản Pin)", "Hành lang năng lượng và chuỗi cung ứng tích hợp sâu nhất thế giới."),
        new("US", "CA", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 355.0, 5.1, "Hoa Kỳ ➔ Canada (Máy móc, Ô tô & Dịch vụ Số)", "Trao đổi linh kiện công nghiệp, phần mềm AI và dịch vụ tài chính Bắc Mỹ."),
        new("MX", "US", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 495.0, 9.8, "Mexico ➔ Hoa Kỳ (Ô tô, Điện tử Nearshoring & Thiết bị Y tế)", "Cửa ngõ sản xuất Nearshoring số 1 phục vụ trực tiếp thị trường Hoa Kỳ."),
        new("US", "MX", "INDUSTRY", "PRECISION_CNC", 325.0, 7.6, "Hoa Kỳ ➔ Mexico (Linh kiện Trung gian, Khí đốt & Nông sản)", "Cung ứng bán thành phẩm công nghiệp, khí đốt Texas và ngũ cốc."),
        new("US", "GB", "SERVICES", "FINTECH", 168.0, 7.2, "Hoa Kỳ ➔ Vương quốc Anh (Dịch vụ Tài chính, AI & Đám mây)", "Trục tài chính xuyên Đại Tây Dương New York – London."),
        new("GB", "US", "ECONOMY", "DIGITAL_BANKING", 148.0, 6.8, "Vương quốc Anh ➔ Hoa Kỳ (Tài chính, Dược phẩm & Hàng không)", "Đầu tư dịch vụ tài chính, bảo hiểm và dược phẩm sinh học."),
        new("US", "DE", "SCIENCE", "AI_AUTOMATION", 118.0, 6.4, "Hoa Kỳ ➔ Đức (Phần mềm AI, Đám mây & LNG)", "Cung cấp dịch vụ đám mây, công nghệ AI và khí tự nhiên hóa lỏng."),
        new("DE", "US", "INDUSTRY", "PRECISION_CNC", 162.0, 4.9, "Đức ➔ Hoa Kỳ (Ô tô, Máy công cụ & Dược phẩm)", "Xuất khẩu máy móc chính xác, xe sang và thiết bị y tế."),
        new("US", "CN", "AGRICULTURE", "AGRITECH_PRECISION", 148.0, 2.8, "Hoa Kỳ ➔ Trung Quốc (Đậu tương, Y tế & Bán dẫn chuyên dụng)", "Thương mại nông sản quy mô lớn, thiết bị hàng không và y tế."),
        new("CN", "US", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 430.0, 2.2, "Trung Quốc ➔ Hoa Kỳ (Điện tử Tiêu dùng, Pin & Hàng hóa)", "Hành lang hàng hóa xuyên Thái Bình Dương đang tái cân bằng sang ASEAN/Mexico."),
        new("US", "JP", "SERVICES", "CLOUD_CYBER", 124.0, 6.9, "Hoa Kỳ ➔ Nhật Bản (Phần mềm AI, Đám mây & Quốc phòng)", "Liên minh công nghệ và dịch vụ số Thái Bình Dương."),
        new("JP", "US", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 152.0, 5.2, "Nhật Bản ➔ Hoa Kỳ (Ô tô Hybrid, Robotics & Thiết bị Chip)", "Dòng vốn FDI sản xuất và thiết bị tự động hóa."),
        new("US", "KR", "SCIENCE", "AI_AUTOMATION", 88.0, 8.4, "Hoa Kỳ ➔ Hàn Quốc (Thiết bị Bán dẫn, Năng lượng & Phần mềm)", "Hợp tác công nghệ AI và chuỗi cung ứng năng lượng sạch."),
        new("KR", "US", "SCIENCE", "SEMICONDUCTOR", 132.0, 11.4, "Hàn Quốc ➔ Hoa Kỳ (Chip Nhớ HBM, Pin EV & Ô tô)", "Đầu tư nhà máy bán dẫn và pin xe điện tại Mỹ."),
        new("US", "NL", "SCIENCE", "CLOUD_CYBER", 92.0, 7.1, "Hoa Kỳ ➔ Hà Lan (Dịch vụ Số, LNG & Đầu tư Vốn)", "Cửa ngõ thương mại và trung tâm dữ liệu châu Âu."),
        new("NL", "US", "SCIENCE", "SEMICONDUCTOR", 54.0, 12.6, "Hà Lan ➔ Hoa Kỳ (Máy Quang khắc Bán dẫn EUV & Hóa chất)", "Cung ứng thiết bị sản xuất chip tiên tiến nhất thế giới."),
        new("US", "CH", "HEALTHCARE", "BIOPHARMA", 48.0, 6.3, "Hoa Kỳ ➔ Thụy Sĩ (Dịch vụ Tài chính & Công nghệ Sinh học)", "Liên kết R&D dược phẩm và quản lý tài sản."),
        new("CH", "US", "HEALTHCARE", "BIOPHARMA", 68.0, 7.8, "Thụy Sĩ ➔ Hoa Kỳ (Dược phẩm Sinh học & Đồng hồ/Cơ khí)", "Xuất khẩu thuốc điều trị ung thư, sinh phẩm và thiết bị đo chính xác."),
        new("US", "IL", "SCIENCE", "CLOUD_CYBER", 38.0, 11.5, "Hoa Kỳ ➔ Israel (Đầu tư R&D AI & Bán dẫn)", "Hợp tác vốn mạo hiểm công nghệ sâu."),
        new("IL", "US", "SCIENCE", "CLOUD_CYBER", 46.0, 13.8, "Israel ➔ Hoa Kỳ (An ninh mạng, Chip AI & MedTech)", "Xuất khẩu phần mềm bảo mật và thiết bị y tế."),
        new("US", "FR", "SERVICES", "CLOUD_CYBER", 74.0, 6.2, "Hoa Kỳ ➔ Pháp (Phần mềm Doanh nghiệp & Năng lượng)", "Trao đổi công nghệ số và dịch vụ hàng không."),
        new("FR", "US", "INDUSTRY", "PRECISION_CNC", 69.0, 6.5, "Pháp ➔ Hoa Kỳ (Hàng không, Hàng xa xỉ & Dược phẩm)", "Xuất khẩu máy bay Airbus, dược phẩm Sanofi và hàng xa xỉ."),
        new("US", "BR", "SCIENCE", "CLOUD_CYBER", 64.0, 5.9, "Hoa Kỳ ➔ Brazil (Thiết bị Công nghệ, Dịch vụ Số & Hóa dầu)", "Thương mại công nghiệp và dịch vụ tài chính châu Mỹ."),
        new("US", "CL", "INDUSTRY", "PRECISION_CNC", 24.0, 6.1, "Hoa Kỳ ➔ Chile (Thiết bị Khai khoáng & Phần mềm)", "Cung cấp công nghệ khai khoáng sạch."),
        new("CL", "US", "ENERGY", "EV_BATTERY_STORAGE", 22.0, 9.4, "Chile ➔ Hoa Kỳ (Đồng tinh luyện, Lithium & Trái cây tươi)", "Khoáng sản chiến lược cho lưới điện và pin xe điện Bắc Mỹ."),
        new("US", "CO", "SERVICES", "FINTECH", 21.0, 5.6, "Hoa Kỳ ➔ Colombia (Dịch vụ Số, Năng lượng & Máy móc)", "Thương mại song phương khu vực Andes."),
        new("CO", "US", "AGRICULTURE", "AGRITECH_PRECISION", 19.5, 5.2, "Colombia ➔ Hoa Kỳ (Dầu thô, Cà phê đặc sản & Hoa tươi)", "Hành lang nông sản và năng lượng Caribe."),
        new("CA", "CN", "AGRICULTURE", "AGRITECH_PRECISION", 32.0, 4.8, "Canada ➔ Trung Quốc (Kali, Ngũ cốc & Gỗ công nghiệp)", "Cung ứng đầu vào nông nghiệp và nguyên liệu."),
        new("CA", "GB", "ECONOMY", "DIGITAL_BANKING", 26.0, 5.1, "Canada ➔ Vương quốc Anh (Vàng, Khoáng sản & Dịch vụ Tài chính)", "Giao thương khối Thịnh vượng chung."),

        // ==================== CHÂU ÂU (DE, GB, FR, IT, ES, NL, CH, SE, NO, PL, UA) ====================
        new("DE", "FR", "INDUSTRY", "PRECISION_CNC", 128.0, 4.2, "Đức ➔ Pháp (Ô tô, Máy móc & Hóa chất)", "Trục công nghiệp lõi của Liên minh Châu Âu."),
        new("FR", "DE", "ENERGY", "SOLAR_WIND", 98.0, 5.1, "Pháp ➔ Đức (Hàng không, Điện hạt nhân & Dược phẩm)", "Xuất khẩu linh kiện Airbus và điện năng sạch sang Đức."),
        new("DE", "NL", "INDUSTRY", "PRECISION_CNC", 116.0, 4.6, "Đức ➔ Hà Lan (Máy móc Công nghiệp & Hóa chất)", "Kết nối vùng công nghiệp Ruhr với cảng biển Rotterdam."),
        new("NL", "DE", "SERVICES", "SMART_COLD_LOGISTICS", 112.0, 5.3, "Hà Lan ➔ Đức (Logistics Cảng Rotterdam, Khí đốt & Nông sản)", "Cửa ngõ nhập khẩu năng lượng và hàng hóa cho Đức."),
        new("DE", "PL", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 96.0, 7.8, "Đức ➔ Ba Lan (Linh kiện Công nghiệp & Vốn FDI)", "Dịch chuyển chuỗi sản xuất công nghiệp sang Ba Lan."),
        new("PL", "DE", "ENERGY", "EV_BATTERY_STORAGE", 94.0, 8.9, "Ba Lan ➔ Đức (Pin Xe điện, Linh kiện Ô tô & Logistics)", "Ba Lan trở thành đối tác chuỗi cung ứng hàng đầu của Đức."),
        new("DE", "IT", "INDUSTRY", "PRECISION_CNC", 88.0, 4.0, "Đức ➔ Ý (Thiết bị Công nghiệp, Xe hơi & Hóa chất)", "Hành lang sản xuất xuyên dãy Alps."),
        new("IT", "DE", "INDUSTRY", "PRECISION_CNC", 82.0, 4.3, "Ý ➔ Đức (Cơ khí Chế tạo, Dược phẩm & Thực phẩm)", "Xuất khẩu máy đóng gói tự động và linh kiện công nghiệp."),
        new("DE", "CH", "INDUSTRY", "PRECISION_CNC", 74.0, 4.7, "Đức ➔ Thụy Sĩ (Máy móc, Ô tô & Vật liệu)", "Giao thương vùng nói tiếng Đức."),
        new("CH", "DE", "HEALTHCARE", "BIOPHARMA", 62.0, 6.2, "Thụy Sĩ ➔ Đức (Dược phẩm, Thiết bị Y tế & Tài chính)", "Cung ứng thuốc sinh học và thiết bị chẩn đoán."),
        new("NO", "DE", "ENERGY", "SOLAR_WIND", 58.0, 6.5, "Na Uy ➔ Đức (Khí đốt Sạch Biển Bắc & Thủy điện)", "Nguồn khí đốt đường ống số 1 thay thế cho Tây Âu."),
        new("NO", "GB", "ENERGY", "SOLAR_WIND", 46.0, 5.8, "Na Uy ➔ Vương quốc Anh (Khí đốt Đường ống & Điện sạch Bắc Hải)", "Đảm bảo an ninh năng lượng Vương quốc Anh."),
        new("GB", "DE", "SERVICES", "FINTECH", 72.0, 4.9, "Vương quốc Anh ➔ Đức (Dịch vụ Tài chính, Dược phẩm & Hàng không)", "Hành lang tài chính và công nghệ London – Frankfurt."),
        new("GB", "FR", "SERVICES", "FINTECH", 56.0, 5.2, "Vương quốc Anh ➔ Pháp (Tài chính, Năng lượng & Du lịch)", "Hành lang đường hầm Eo biển Manche."),
        new("GB", "NL", "ENERGY", "SOLAR_WIND", 49.0, 5.4, "Vương quốc Anh ➔ Hà Lan (Dầu khí, Tài chính & Dịch vụ Số)", "Cụm thương mại Biển Bắc."),
        new("FR", "IT", "INDUSTRY", "PRECISION_CNC", 54.0, 4.4, "Pháp ➔ Ý (Hàng xa xỉ, Hóa chất & Năng lượng)", "Chuỗi giá trị thời trang và công nghiệp Địa Trung Hải."),
        new("FR", "ES", "INDUSTRY", "PRECISION_CNC", 58.0, 5.0, "Pháp ➔ Tây Ban Nha (Ô tô, Hàng không & Dịch vụ)", "Hành lang Tây Nam Âu."),
        new("ES", "FR", "AGRICULTURE", "AGRITECH_PRECISION", 52.0, 5.6, "Tây Ban Nha ➔ Pháp (Nông sản, Ô tô & Điện mặt trời)", "Cung ứng rau quả và phương tiện lắp ráp cho Tây Âu."),
        new("ES", "DE", "ENERGY", "SOLAR_WIND", 44.0, 6.8, "Tây Ban Nha ➔ Đức (Hydro Xanh, Ô tô & Du lịch)", "Xuất khẩu năng lượng tái tạo và dịch vụ du lịch."),
        new("SE", "DE", "INDUSTRY", "GREEN_MATERIALS", 34.0, 6.9, "Thụy Điển ➔ Đức (Thép Xanh, Gỗ công nghiệp & Viễn thông)", "Cung ứng vật liệu phát thải thấp cho công nghiệp Đức."),
        new("SE", "NO", "SERVICES", "CLOUD_CYBER", 24.0, 5.7, "Thụy Điển ➔ Na Uy (Phần mềm, Bán lẻ & Công nghiệp)", "Thị trường thống nhất bán đảo Scandinavia."),
        new("PL", "UA", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 18.5, 14.2, "Ba Lan ➔ Ukraine (Vật liệu Tái thiết, Năng lượng & Logistics)", "Cửa ngõ viện trợ, tái thiết hạ tầng và trung chuyển hàng hóa Ukraine."),
        new("UA", "PL", "AGRICULTURE", "AGRITECH_PRECISION", 14.0, 8.5, "Ukraine ➔ Ba Lan (Ngũ cốc, Dầu hướng dương & Nhân lực CNTT)", "Hành lang nông sản và dịch vụ số Đông Âu."),
        new("IT", "CH", "INDUSTRY", "PRECISION_CNC", 38.0, 4.8, "Ý ➔ Thụy Sĩ (Vàng tinh chế, Thời trang & Cơ khí)", "Giao thương vùng Lombardy – Zurich."),
        new("NL", "GB", "SERVICES", "SMART_COLD_LOGISTICS", 62.0, 5.1, "Hà Lan ➔ Vương quốc Anh (Nông sản, Hóa chất & Logistics)", "Chuỗi cung ứng thực phẩm và cảng biển."),
        new("TR", "DE", "INDUSTRY", "PRECISION_CNC", 32.0, 7.2, "Thổ Nhĩ Kỳ ➔ Đức (Linh kiện Ô tô, Dệt may & Điện gia dụng)", "Công xưởng nearshoring quan trọng bên ngoài EU."),
        new("DE", "TR", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 36.0, 7.5, "Đức ➔ Thổ Nhĩ Kỳ (Máy móc Công nghiệp & Hóa chất)", "Đầu tư thiết bị sản xuất và công nghệ."),

        // ==================== ĐÔNG Á & CHÂU ĐẠI DƯƠNG (CN, JP, KR, TW, AU, NZ) ====================
        new("CN", "JP", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 158.0, 3.8, "Trung Quốc ➔ Nhật Bản (Điện tử, Dệt may & Pin EV)", "Chuỗi cung ứng hàng tiêu dùng và linh kiện Đông Á."),
        new("JP", "CN", "SCIENCE", "SEMICONDUCTOR", 132.0, 4.1, "Nhật Bản ➔ Trung Quốc (Thiết bị Bán dẫn, Hóa chất & Robotics)", "Cung ứng vật liệu lõi và robot tự động hóa nhà máy."),
        new("CN", "KR", "INDUSTRY", "EV_BATTERY_STORAGE", 148.0, 5.2, "Trung Quốc ➔ Hàn Quốc (Tiền chất Pin, Hóa chất & Điện tử)", "Liên kết chuỗi cung ứng pin và hiển thị."),
        new("KR", "CN", "SCIENCE", "SEMICONDUCTOR", 142.0, 4.9, "Hàn Quốc ➔ Trung Quốc (Chip Nhớ, Thiết bị & Hóa dầu)", "Xuất khẩu bán dẫn và linh kiện công nghệ cao."),
        new("TW", "CN", "SCIENCE", "SEMICONDUCTOR", 138.0, 6.4, "Đài Loan ➔ Trung Quốc (Vi mạch Bán dẫn & Linh kiện ICT)", "Cung ứng chip xử lý cho hệ sinh thái lắp ráp."),
        new("TW", "US", "SCIENCE", "SEMICONDUCTOR", 116.0, 19.4, "Đài Loan ➔ Hoa Kỳ (Chip AI 3nm & Máy chủ GPU)", "Hành lang phần cứng AI tăng trưởng nhanh nhất thế giới."),
        new("TW", "JP", "SCIENCE", "SEMICONDUCTOR", 38.0, 11.2, "Đài Loan ➔ Nhật Bản (Hợp tác Fab Kumamoto & Chip)", "Liên minh chế tạo bán dẫn Nhật – Đài."),
        new("AU", "CN", "ENERGY", "EV_BATTERY_STORAGE", 128.0, 5.6, "Úc ➔ Trung Quốc (Quặng sắt, Lithium, LNG & Nông sản)", "Nguồn nguyên liệu công nghiệp và pin xe điện lớn nhất của Trung Quốc."),
        new("CN", "AU", "INDUSTRY", "SOLAR_WIND", 68.0, 7.4, "Trung Quốc ➔ Úc (Pin Mặt trời, Xe điện & Thiết bị)", "Cung cấp thiết bị chuyển đổi năng lượng xanh cho Úc."),
        new("AU", "JP", "ENERGY", "SOLAR_WIND", 58.0, 6.2, "Úc ➔ Nhật Bản (LNG, Hydro Xanh & Khoáng sản)", "Đảm bảo an ninh năng lượng cho Nhật Bản."),
        new("AU", "KR", "ENERGY", "EV_BATTERY_STORAGE", 42.0, 7.1, "Úc ➔ Hàn Quốc (Lithium, LNG & Than luyện kim)", "Đầu vào cho công nghiệp pin và thép Hàn Quốc."),
        new("AU", "NZ", "SERVICES", "DIGITAL_BANKING", 21.0, 4.5, "Úc ➔ New Zealand (Tài chính, Hàng hóa & Du lịch)", "Khối thị trường chung xuyên biển Tasman."),
        new("NZ", "CN", "AGRICULTURE", "AGRITECH_PRECISION", 18.5, 5.4, "New Zealand ➔ Trung Quốc (Sữa công nghệ cao, Thịt & Gỗ)", "Thương hiệu thực phẩm sạch dẫn đầu thị trường châu Á."),
        new("CN", "DE", "ENERGY", "EV_BATTERY_STORAGE", 118.0, 6.9, "Trung Quốc ➔ Đức (Pin LFP, Điện tử & Xe điện)", "Mở rộng chuỗi cung ứng năng lượng sạch sang châu Âu."),
        new("DE", "CN", "INDUSTRY", "PRECISION_CNC", 98.0, 3.2, "Đức ➔ Trung Quốc (Ô tô, Máy công cụ & Hóa chất)", "Đầu tư công nghệ công nghiệp BASF, BMW, Siemens."),
        new("CN", "GB", "INDUSTRY", "CROSSBORDER_ECOM", 84.0, 6.4, "Trung Quốc ➔ Vương quốc Anh (Thương mại Điện tử, Điện tử & Năng lượng Xanh)", "Xuất khẩu B2C và thiết bị điện gió/pin."),
        new("CN", "NL", "SERVICES", "CROSSBORDER_ECOM", 92.0, 7.1, "Trung Quốc ➔ Hà Lan (Cửa ngõ Hàng hóa & TMĐT vào EU)", "Cảng Rotterdam tiếp nhận hàng hóa xuyên lục địa."),
        new("CN", "BR", "INDUSTRY", "SOLAR_WIND", 68.0, 10.4, "Trung Quốc ➔ Brazil (Tấm pin Mặt trời, Xe điện BYD & Viễn thông)", "Đầu tư chuyển đổi xanh và hạ tầng tại Nam Mỹ."),
        new("BR", "CN", "AGRICULTURE", "AGRITECH_PRECISION", 104.0, 8.2, "Brazil ➔ Trung Quốc (Đậu tương, Quặng sắt, Dầu thô & Thịt)", "Hành lang lương thực và nguyên liệu chiến lược Nam Bán Cầu."),

        // ==================== ĐÔNG NAM Á & VIỆT NAM (VN, SG, TH, ID, MY, PH) ====================
        new("VN", "US", "INDUSTRY", "CROSSBORDER_ECOM", 124.0, 11.4, "Việt Nam ➔ Hoa Kỳ (Điện tử, Dệt may, Giày dép & Đồ gỗ)", "Thị trường xuất khẩu số 1 của Việt Nam với tăng trưởng ổn định."),
        new("VN", "CN", "AGRICULTURE", "SMART_COLD_LOGISTICS", 66.0, 9.8, "Việt Nam ➔ Trung Quốc (Nông sản, Sầu riêng, Linh kiện & Thủy sản)", "Hành lang thương mại biên giới và cảng biển phía Nam Trung Quốc."),
        new("CN", "VN", "INDUSTRY", "INDUSTRIAL_PARKS", 118.0, 10.6, "Trung Quốc ➔ Việt Nam (Nguyên phụ liệu, Máy móc & Vốn KCN)", "Chuỗi cung ứng phụ trợ và đầu tư nhà máy chuyển dịch vào Việt Nam."),
        new("VN", "DE", "INDUSTRY", "CROSSBORDER_ECOM", 14.5, 9.2, "Việt Nam ➔ Đức (Hiệp định EVFTA: Điện tử, Cà phê & Da giày)", "Cửa ngõ tiếp cận thị trường Liên minh Châu Âu."),
        new("VN", "JP", "SERVICES", "AI_AUTOMATION", 26.5, 10.4, "Việt Nam ➔ Nhật Bản (Xuất khẩu Phần mềm IT, Thủy sản & Dệt may)", "Việt Nam là đối tác gia công phần mềm và nhân lực số lớn thứ 2 của Nhật."),
        new("VN", "KR", "INDUSTRY", "PRECISION_CNC", 28.0, 8.9, "Việt Nam ➔ Hàn Quốc (Điện tử, Nông sản & Dịch vụ Du lịch)", "Giao thương song phương gắn với cộng đồng FDI Hàn Quốc."),
        new("KR", "VN", "SCIENCE", "SEMICONDUCTOR", 58.0, 9.5, "Hàn Quốc ➔ Việt Nam (Bán dẫn, Màn hình OLED & Vốn FDI)", "Đầu tư tổ hợp Samsung, Amkor, LG tại miền Bắc và Hải Phòng."),
        new("JP", "VN", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 24.0, 7.8, "Nhật Bản ➔ Việt Nam (Vốn ODA Hạ tầng, Linh kiện & Y tế)", "Đầu tư hạ tầng đô thị, khu công nghiệp và sản xuất chính xác."),
        new("SG", "VN", "ECONOMY", "FINTECH", 29.0, 12.2, "Singapore ➔ Việt Nam (Vốn FDI, KCN VSIP & Tài chính Số)", "Nhà đầu tư FDI hàng đầu vào bất động sản KCN xanh và fintech Việt Nam."),
        new("VN", "SG", "SERVICES", "SMART_COLD_LOGISTICS", 12.5, 10.1, "Việt Nam ➔ Singapore (Trung chuyển Hàng hải, Dầu thô & Dịch vụ Số)", "Kết nối cảng Cái Mép - Lạch Huyện với trung tâm trung chuyển Singapore."),
        new("SG", "MY", "SCIENCE", "CLOUD_CYBER", 96.0, 13.5, "Singapore ➔ Malaysia (Khu Kinh tế Johor-Singapore & Data Center)", "Mở rộng trung tâm dữ liệu AI và chuỗi bán dẫn xuyên eo biển Johor."),
        new("MY", "SG", "INDUSTRY", "SEMICONDUCTOR", 84.0, 10.8, "Malaysia ➔ Singapore (Chip đóng gói ATP, Nông sản & Điện sạch)", "Cung ứng linh kiện điện tử và hàng hóa thiết yếu."),
        new("MY", "US", "SCIENCE", "SEMICONDUCTOR", 48.0, 14.2, "Malaysia ➔ Hoa Kỳ (Bán dẫn Đóng gói Kiểm thử & Thiết bị Y tế)", "Cụm bán dẫn Penang phục vụ trực tiếp các hãng chip Mỹ."),
        new("MY", "CN", "INDUSTRY", "SEMICONDUCTOR", 52.0, 8.4, "Malaysia ➔ Trung Quốc (Mạch tích hợp IC, Dầu cọ & Hóa chất)", "Thương mại bán dẫn và nguyên liệu Đông Á."),
        new("ID", "CN", "ENERGY", "EV_BATTERY_STORAGE", 74.0, 15.2, "Indonesia ➔ Trung Quốc (Niken Tinh chế, Than & Thép không gỉ)", "Mắt xích nguyên liệu pin xe điện LFP/NMC."),
        new("ID", "JP", "ENERGY", "SOLAR_WIND", 28.0, 6.8, "Indonesia ➔ Nhật Bản (LNG, Khoáng sản & Phụ tùng Ô tô)", "Hợp tác chuyển đổi năng lượng xanh AZEC."),
        new("ID", "SG", "SERVICES", "FINTECH", 36.0, 9.4, "Indonesia ➔ Singapore (Tài chính, Dầu khí & Thương mại số)", "Trục kinh tế số lớn nhất ASEAN."),
        new("TH", "US", "INDUSTRY", "PRECISION_CNC", 54.0, 8.2, "Thái Lan ➔ Hoa Kỳ (Thiết bị Lưu trữ Dữ liệu, Lốp xe & Thực phẩm)", "Xuất khẩu linh kiện công nghiệp và nông sản chế biến."),
        new("TH", "VN", "INDUSTRY", "CROSSBORDER_ECOM", 13.5, 7.6, "Thái Lan ➔ Việt Nam (Bán lẻ, Hóa dầu & Linh kiện Ô tô)", "Mở rộng chuỗi bán lẻ và vật liệu xây dựng."),
        new("VN", "TH", "AGRICULTURE", "SMART_COLD_LOGISTICS", 9.8, 8.4, "Việt Nam ➔ Thái Lan (Điện tử, Thép & Thủy sản)", "Hành lang kinh tế Đông – Tây Tiểu vùng Mê Kông."),
        new("PH", "US", "SERVICES", "CLOUD_CYBER", 32.0, 10.6, "Philippines ➔ Hoa Kỳ (Dịch vụ BPO, Phần mềm & Bán dẫn)", "Trung tâm dịch vụ khách hàng và kỹ thuật số tiếng Anh hàng đầu châu Á."),
        new("PH", "JP", "INDUSTRY", "PRECISION_CNC", 18.0, 7.4, "Philippines ➔ Nhật Bản (Dây dẫn điện Ô tô, Khoáng sản & Nhân lực)", "Chuỗi cung ứng phụ trợ và lao động kỹ thuật."),

        // ==================== NAM Á & TRUNG ĐÔNG (IN, SA, AE, QA, IL, PK, BD) ====================
        new("SA", "CN", "ENERGY", "SOLAR_WIND", 82.0, 7.4, "Ả Rập Xê Út ➔ Trung Quốc (Dầu thô, Hóa dầu & Đầu tư Vision 2030)", "Khách hàng năng lượng lớn nhất của Saudi Aramco kết hợp hợp tác điện mặt trời."),
        new("CN", "SA", "CONSTRUCTION", "SMART_URBAN", 48.0, 16.5, "Trung Quốc ➔ Ả Rập Xê Út (Hạ tầng Siêu đô thị, Pin Mặt trời & 5G)", "Tham gia xây dựng hạ tầng năng lượng sạch và viễn thông Vision 2030."),
        new("SA", "IN", "ENERGY", "SOLAR_WIND", 46.0, 8.9, "Ả Rập Xê Út ➔ Ấn Độ (Dầu thô, Phân bón & Quỹ đầu tư PIF)", "Hành lang năng lượng và hạ tầng biển Ả Rập."),
        new("SA", "JP", "ENERGY", "SOLAR_WIND", 39.0, 4.8, "Ả Rập Xê Út ➔ Nhật Bản (Dầu thô & Amoniac Xanh)", "Đối tác chiến lược hydro và amoniac sạch."),
        new("AE", "IN", "ECONOMY", "FINTECH", 54.0, 12.8, "UAE ➔ Ấn Độ (Hiệp định CEPA: Vàng, Dầu khí & Vốn Đầu tư)", "Hành lang thương mại không thuế quan tăng trưởng nhanh nhất Tây Á."),
        new("IN", "AE", "SERVICES", "CROSSBORDER_ECOM", 38.0, 13.4, "Ấn Độ ➔ UAE (Trang sức, Dược phẩm, Phần mềm & Thực phẩm)", "Trung tâm tái xuất hàng hóa Ấn Độ đi châu Phi và châu Âu."),
        new("AE", "VN", "SERVICES", "SMART_COLD_LOGISTICS", 14.2, 16.2, "UAE ➔ Việt Nam (Hiệp định CEPA: Logistics Hàng không, Vốn & Hóa dầu)", "Mở rộng kết nối hàng không Emirates/Etihad và quỹ đầu tư UAE vào Việt Nam."),
        new("QA", "CN", "ENERGY", "SOLAR_WIND", 28.0, 9.5, "Qatar ➔ Trung Quốc (Hợp đồng LNG Dài hạn 27 năm)", "Đảm bảo nguồn cung khí đốt hóa lỏng cho công nghiệp duyên hải Trung Quốc."),
        new("QA", "DE", "ENERGY", "SOLAR_WIND", 24.0, 10.2, "Qatar ➔ Đức/Châu Âu (LNG Thay thế qua Cảng Biển Bắc)", "Bổ sung nguồn cung khí đốt hóa lỏng cho Tây Âu."),
        new("IN", "US", "SERVICES", "AI_AUTOMATION", 94.0, 14.6, "Ấn Độ ➔ Hoa Kỳ (Dịch vụ IT, AI, Dược phẩm & Điện tử Apple)", "Trụ cột xuất khẩu phần mềm, Global Capability Centers và iPhone lắp ráp tại Ấn Độ."),
        new("IN", "GB", "SERVICES", "FINTECH", 28.0, 11.2, "Ấn Độ ➔ Vương quốc Anh (Phần mềm CNTT, Dược phẩm & Dịch vụ)", "Hợp tác công nghệ và tài chính Khối Thịnh vượng chung."),
        new("BD", "DE", "INDUSTRY", "CROSSBORDER_ECOM", 14.5, 8.8, "Bangladesh ➔ Đức/EU (Dệt may Bền vững & Giày dép)", "Công xưởng dệt may xuất khẩu lớn sang thị trường châu Âu."),
        new("CN", "PK", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 22.0, 8.5, "Trung Quốc ➔ Pakistan (Hành lang Kinh tế CPEC, Điện lực & Cảng Gwadar)", "Đầu tư hạ tầng giao thông và năng lượng Nam Á."),

        // ==================== CHÂU PHI & MỸ LATINH (EG, ZA, NG, KE, MA, ET, BR, AR, CL) ====================
        new("EG", "DE", "ENERGY", "SOLAR_WIND", 11.5, 13.8, "Ai Cập ➔ Đức/EU (Hydro Xanh Kênh đào Suez & Khí đốt)", "Dự án năng lượng tái tạo vùng Địa Trung Hải."),
        new("EG", "SA", "SERVICES", "SMART_COLD_LOGISTICS", 13.0, 9.4, "Ai Cập ➔ Ả Rập Xê Út (Nông sản, Du lịch & Nhân lực)", "Hành lang kinh tế Biển Đỏ."),
        new("MA", "FR", "INDUSTRY", "PRECISION_CNC", 19.5, 11.6, "Ma-rốc ➔ Pháp/EU (Ô tô Lắp ráp, Dây điện & Phân bón Photphat)", "Trung tâm sản xuất ô tô gần bờ ngay cửa ngõ Tây Âu."),
        new("MA", "ES", "INDUSTRY", "SOLAR_WIND", 22.0, 12.1, "Ma-rốc ➔ Tây Ban Nha (Ô tô, Dệt may & Kết nối Eo biển Gibraltar)", "Hành lang thương mại năng động nhất Bắc Phi."),
        new("ZA", "CN", "INDUSTRY", "EV_BATTERY_STORAGE", 29.0, 6.4, "Nam Phi ➔ Trung Quốc (Bạch kim, Mangan, Crom & Quặng sắt)", "Khoáng sản công nghiệp và kim loại quý."),
        new("ZA", "GB", "ECONOMY", "FINTECH", 14.5, 5.8, "Nam Phi ➔ Vương quốc Anh (Khoáng sản quý, Nông sản & Tài chính)", "Kết nối tài chính London – Johannesburg."),
        new("NG", "IN", "ENERGY", "SOLAR_WIND", 18.0, 7.9, "Nigeria ➔ Ấn Độ (Dầu thô & Khí hóa lỏng)", "Nguồn cung năng lượng Tây Phi cho nhà máy lọc dầu Ấn Độ."),
        new("NG", "NL", "ENERGY", "SOLAR_WIND", 15.5, 6.2, "Nigeria ➔ Hà Lan/EU (Dầu thô, LNG & Ca cao)", "Thương mại năng lượng qua Đại Tây Dương."),
        new("KE", "GB", "AGRICULTURE", "AGRITECH_PRECISION", 5.8, 9.6, "Kenya ➔ Vương quốc Anh/EU (Trà, Hoa tươi, Nông sản & Fintech)", "Xuất khẩu nông sản công nghệ cao Đông Phi."),
        new("ET", "CN", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 6.4, 10.2, "Ethiopia ➔ Trung Quốc (Nông sản Cà phê, Da thuộc & Hàng không)", "Kết nối hạ tầng Sừng châu Phi."),
        new("AR", "BR", "INDUSTRY", "PRECISION_CNC", 18.5, 7.1, "Argentina ➔ Brazil (Ô tô, Lúa mì & Khí đốt Vaca Muerta)", "Trục thương mại lõi khối Mercosur."),
        new("BR", "AR", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 17.0, 6.8, "Brazil ➔ Argentina (Máy móc, Thép & Linh kiện Ô tô)", "Cân bằng chuỗi sản xuất Nam Mỹ."),
        new("AR", "CN", "AGRICULTURE", "AGRITECH_PRECISION", 14.5, 9.2, "Argentina ➔ Trung Quốc (Đậu tương, Lithium & Thịt bò)", "Cung ứng lương thực và nguyên liệu pin."),
        new("CL", "CN", "ENERGY", "EV_BATTERY_STORAGE", 38.0, 10.8, "Chile ➔ Trung Quốc (Đồng tinh chế & Lithium Carbonate)", "Hành lang khoáng sản chuyển đổi xanh xuyên Thái Bình Dương."),
        new("BR", "US", "INDUSTRY", "PRECISION_CNC", 44.0, 5.9, "Brazil ➔ Hoa Kỳ (Dầu thô, Thép, Máy bay Embraer & Cà phê)", "Giao thương lớn nhất Tây Bán Cầu phía Nam."),

        // ==================== BỔ SUNG HÀNH LANG LIÊN LỤC ĐỊA ĐỂ ĐẠT 185+ TUYẾN 2026 ====================
        new("RU", "SA", "AGRICULTURE", "AGRITECH_PRECISION", 5.4, 12.1, "Nga ➔ Ả Rập Xê Út (Lúa mạch, Ngũ cốc & Thực phẩm Halal)", "Mở rộng xuất khẩu nông sản và hợp tác năng lượng OPEC+."),
        new("CN", "KZ", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 28.0, 14.5, "Trung Quốc ➔ Kazakhstan (Đường sắt Vành đai & Con đường)", "Hành lang vận tải bộ nối Trung Quốc - Trung Á - Châu Âu."),
        new("KZ", "CN", "ENERGY", "SOLAR_WIND", 24.0, 10.2, "Kazakhstan ➔ Trung Quốc (Dầu khí, Uranium & Đồng)", "Nguồn cung uranium số 1 thế giới cho điện hạt nhân Trung Quốc."),
        new("TR", "AE", "ECONOMY", "FINTECH", 21.0, 18.2, "Thổ Nhĩ Kỳ ➔ UAE (Hiệp định CEPA: Vàng, Hàng hóa & Xây dựng)", "Mở rộng hành lang thương mại vùng Vịnh - Địa Trung Hải."),
        new("AE", "SA", "SERVICES", "SMART_COLD_LOGISTICS", 38.0, 10.4, "UAE ➔ Ả Rập Xê Út (Logistics Tái xuất, Tài chính & AI)", "Trục kinh tế lớn nhất Hội đồng Hợp tác Vùng Vịnh (GCC)."),
        new("SA", "AE", "ENERGY", "SOLAR_WIND", 31.0, 8.6, "Ả Rập Xê Út ➔ UAE (Hóa dầu, Vật liệu & Năng lượng)", "Liên kết chuỗi cung ứng công nghiệp vùng Vịnh."),
        new("AE", "EG", "CONSTRUCTION", "SMART_URBAN", 19.0, 17.5, "UAE ➔ Ai Cập (Đầu tư Đô thị Ras El-Hekma & Cảng biển)", "Dòng vốn đầu tư trực tiếp 35 tỷ USD phát triển đô thị Địa Trung Hải."),
        new("SA", "GB", "ECONOMY", "DIGITAL_BANKING", 18.5, 7.8, "Ả Rập Xê Út ➔ Vương quốc Anh (Đầu tư Tài chính & Bất động sản)", "Dòng vốn quỹ đầu tư quốc gia PIF vào hạ tầng và công nghệ Anh."),
        new("SA", "US", "ENERGY", "AI_AUTOMATION", 32.0, 9.2, "Ả Rập Xê Út ➔ Hoa Kỳ (Dầu thô & Hợp tác Trung tâm Dữ liệu AI)", "Quan hệ năng lượng và đầu tư chip AI."),
        new("US", "SA", "SCIENCE", "AI_AUTOMATION", 28.0, 13.4, "Hoa Kỳ ➔ Ả Rập Xê Út (Hạ tầng AI, Hàng không & Công nghệ)", "Cung cấp chip AI, máy bay và phần mềm đám mây cho Vision 2030."),
        new("US", "AE", "SCIENCE", "AI_AUTOMATION", 31.0, 14.1, "Hoa Kỳ ➔ UAE (Chip AI, Hàng không & Dịch vụ Tài chính)", "Liên minh công nghệ G42 - Microsoft và dịch vụ tài chính."),
        new("AE", "GB", "ECONOMY", "FINTECH", 26.0, 9.6, "UAE ➔ Vương quốc Anh (Vốn Quỹ Quốc gia, Hàng không & Tài chính)", "Trục vốn Dubai - Abu Dhabi - London."),
        new("QA", "JP", "ENERGY", "SOLAR_WIND", 19.5, 5.4, "Qatar ➔ Nhật Bản (LNG & Khí sạch)", "Nguồn cung khí hóa lỏng ổn định cho Đông Á."),
        new("QA", "IN", "ENERGY", "SOLAR_WIND", 18.0, 8.9, "Qatar ➔ Ấn Độ (LNG Gia hạn Dài hạn đến 2048)", "Hợp đồng khí đốt 7,5 triệu tấn/năm phục vụ tăng trưởng Ấn Độ."),
        new("IL", "DE", "SCIENCE", "CLOUD_CYBER", 11.5, 10.4, "Israel ➔ Đức (An ninh mạng, MedTech & Công nghệ Quốc phòng)", "Hợp tác công nghệ cao và y tế châu Âu."),
        new("IN", "DE", "SERVICES", "CLOUD_CYBER", 24.0, 11.8, "Ấn Độ ➔ Đức (Kỹ thuật Phần mềm, Dược phẩm & Dệt may)", "Đối tác công nghệ và nhân lực kỹ thuật hàng đầu tại EU."),
        new("DE", "IN", "INDUSTRY", "PRECISION_CNC", 21.0, 9.6, "Đức ➔ Ấn Độ (Máy móc Công nghiệp, Hóa chất & Năng lượng Xanh)", "Đầu tư sản xuất và công nghệ sạch."),
        new("IN", "JP", "SERVICES", "AI_AUTOMATION", 16.0, 11.2, "Ấn Độ ➔ Nhật Bản (Dịch vụ IT, Hóa chất & Nhân lực Số)", "Hợp tác kỹ sư phần mềm và chuỗi cung ứng Ấn Độ - Nhật Bản."),
        new("JP", "IN", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 22.0, 12.5, "Nhật Bản ➔ Ấn Độ (Đường sắt Cao tốc, Vốn FDI & Thiết bị)", "Tài trợ và chuyển giao công nghệ hạ tầng giao thông."),
        new("IN", "SG", "SERVICES", "FINTECH", 26.5, 13.1, "Ấn Độ ➔ Singapore (Liên kết Thanh toán UPI-PayNow & IT)", "Kết nối thanh toán bán lẻ xuyên biên giới đầu tiên tại châu Á."),
        new("SG", "IN", "ECONOMY", "DIGITAL_BANKING", 29.0, 11.4, "Singapore ➔ Ấn Độ (Vốn FDI Tài chính, Bất động sản & Logistics)", "Nhà đầu tư FDI lớn nhất vào thị trường Ấn Độ."),
        new("CN", "IN", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 116.0, 6.4, "Trung Quốc ➔ Ấn Độ (Linh kiện Điện tử, Dược chất & Máy móc)", "Cung ứng đầu vào trung gian cho công xưởng Ấn Độ."),
        new("IN", "CN", "INDUSTRY", "BIOPHARMA", 19.0, 4.2, "Ấn Độ ➔ Trung Quốc (Hóa chất, Quặng sắt & Hải sản)", "Thương mại nguyên liệu và hóa chất cơ bản."),
        new("KR", "IN", "INDUSTRY", "EV_BATTERY_STORAGE", 24.0, 10.6, "Hàn Quốc ➔ Ấn Độ (Ô tô Hyundai, Điện tử & Thép)", "Mở rộng nhà máy xe điện và điện tử tại Chennai - Noida."),
        new("TW", "IN", "SCIENCE", "SEMICONDUCTOR", 14.5, 22.0, "Đài Loan ➔ Ấn Độ (Lắp ráp iPhone Foxconn & Fab Bán dẫn)", "Làn sóng dịch chuyển lắp ráp điện tử sang miền Nam Ấn Độ."),
        new("TW", "VN", "INDUSTRY", "SEMICONDUCTOR", 22.0, 13.8, "Đài Loan ➔ Việt Nam (Sản xuất Điện tử, Bo mạch PCB & Vốn FDI)", "Foxconn, Pegatron, Compal mở rộng tổ hợp tại Bắc Giang - Hải Phòng."),
        new("VN", "TW", "SERVICES", "AI_AUTOMATION", 8.5, 11.0, "Việt Nam ➔ Đài Loan (Linh kiện, Nông sản & Hợp tác Kỹ sư Chip)", "Kết nối chuỗi cung ứng bán dẫn và nhân lực kỹ thuật."),
        new("VN", "AU", "INDUSTRY", "CROSSBORDER_ECOM", 11.2, 12.6, "Việt Nam ➔ Úc (Thủy sản, Giày dép, Đồ gỗ & Điện tử)", "Đối tác chiến lược toàn diện Nam Bán Cầu."),
        new("AU", "VN", "ENERGY", "SOLAR_WIND", 9.8, 10.4, "Úc ➔ Việt Nam (Than sạch, Bông, Lúa mì & Giáo dục RMIT)", "Cung ứng nguyên liệu và đào tạo nhân lực quốc tế."),
        new("SG", "AU", "ECONOMY", "DIGITAL_BANKING", 28.0, 7.6, "Singapore ➔ Úc (Tài chính, Công nghệ & Trung chuyển Hàng hải)", "Hành lang đầu tư song phương Đông Nam Á - Châu Đại Dương."),
        new("AU", "SG", "ENERGY", "SOLAR_WIND", 26.0, 11.2, "Úc ➔ Singapore (Năng lượng Sạch, Khoáng sản & Giáo dục)", "Dự án truyền tải điện mặt trời và hydro xanh."),
        new("SG", "TH", "SERVICES", "FINTECH", 24.0, 8.2, "Singapore ➔ Thái Lan (Liên kết PromptPay-PayNow & Vốn FDI)", "Kết nối thanh toán QR xuyên biên giới và ngân hàng số."),
        new("TH", "CN", "AGRICULTURE", "SMART_COLD_LOGISTICS", 42.0, 9.6, "Thái Lan ➔ Trung Quốc (Trái cây Nhiệt đới, Cao su & Linh kiện EV)", "Xuất khẩu sầu riêng và hợp tác sản xuất xe điện."),
        new("CN", "TH", "ENERGY", "EV_BATTERY_STORAGE", 58.0, 14.8, "Trung Quốc ➔ Thái Lan (Nhà máy Xe điện BYD/SAIC & Pin)", "Thái Lan trở thành cứ điểm sản xuất EV lớn nhất ASEAN của Trung Quốc."),
        new("CN", "MY", "INDUSTRY", "INDUSTRIAL_PARKS", 64.0, 10.2, "Trung Quốc ➔ Malaysia (Đường sắt ECRL, Cảng biển & Điện tử)", "Đầu tư hạ tầng và chuỗi cung ứng bán dẫn."),
        new("CN", "SG", "SERVICES", "FINTECH", 72.0, 8.8, "Trung Quốc ➔ Singapore (Trụ sở Khu vực, Tài chính & Vận tải biển)", "Trung tâm quản trị vốn khu vực châu Á của doanh nghiệp Trung Quốc."),
        new("SG", "CN", "ECONOMY", "DIGITAL_BANKING", 68.0, 7.4, "Singapore ➔ Trung Quốc (Vốn Đầu tư FDI, Logistics & BĐS Công nghiệp)", "Nhà đầu tư nước ngoài hàng đầu vào Trung Quốc."),
        new("JP", "SG", "ECONOMY", "FINTECH", 34.0, 6.4, "Nhật Bản ➔ Singapore (Tài chính, Thiết bị Bán dẫn & Hàng hải)", "Trục tài chính – công nghệ châu Á."),
        new("JP", "TH", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 36.0, 4.9, "Nhật Bản ➔ Thái Lan (Ô tô, Robotics & Tự động hóa Nhà máy)", "Cụm công nghiệp ô tô truyền thống và nâng cấp tự động hóa."),
        new("JP", "MY", "SCIENCE", "SEMICONDUCTOR", 22.0, 8.6, "Nhật Bản ➔ Malaysia (Bán dẫn, Hóa chất & Vật liệu Pin)", "Đầu tư chuỗi cung ứng bán dẫn và năng lượng sạch."),
        new("KR", "ID", "ENERGY", "EV_BATTERY_STORAGE", 18.5, 16.4, "Hàn Quốc ➔ Indonesia (Nhà máy Pin Xe điện Hyundai-LG & Thép)", "Liên doanh khai thác niken và sản xuất pin EV tại Karawang."),
        new("KR", "JP", "SCIENCE", "SEMICONDUCTOR", 34.0, 6.2, "Hàn Quốc ➔ Nhật Bản (Chip Nhớ, Hóa dầu & Du lịch)", "Bình thường hóa hợp tác chuỗi cung ứng bán dẫn Đông Á."),
        new("JP", "KR", "SCIENCE", "SEMICONDUCTOR", 48.0, 7.1, "Nhật Bản ➔ Hàn Quốc (Vật liệu Quang khắc, Máy móc & Thép)", "Cung ứng hóa chất siêu tinh khiết cho sản xuất chip."),
        new("CN", "MX", "INDUSTRY", "INDUSTRIAL_PARKS", 78.0, 13.5, "Trung Quốc ➔ Mexico (Linh kiện Ô tô, Thiết bị & Nhà máy Nearshoring)", "Đặt cơ sở sản xuất phục vụ chuỗi cung ứng Bắc Mỹ."),
        new("DE", "MX", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 22.0, 8.4, "Đức ➔ Mexico (Ô tô VW/BMW, Thiết bị Y tế & Hóa chất)", "Cụm sản xuất ô tô châu Âu tại Puebla - San Luis Potosí."),
        new("CA", "MX", "INDUSTRY", "PRECISION_CNC", 29.0, 6.8, "Canada ➔ Mexico (Linh kiện Ô tô, Nông sản & Khai khoáng)", "Đối tác trong hiệp định USMCA."),
        new("MX", "CA", "INDUSTRY", "PRECISION_CNC", 34.0, 7.4, "Mexico ➔ Canada (Ô tô Lắp ráp, Điện tử & Nông sản)", "Thương mại ba bên Bắc Mỹ."),
        new("CL", "JP", "ENERGY", "EV_BATTERY_STORAGE", 11.5, 7.2, "Chile ➔ Nhật Bản (Đồng, Lithium & Hải sản Cá hồi)", "Cung cấp nguyên liệu cho công nghiệp Nhật Bản."),
        new("CL", "BR", "AGRICULTURE", "SEAFOOD_EXPORT", 9.2, 6.5, "Chile ➔ Brazil (Đồng, Cá hồi & Du lịch)", "Thương mại nội khối Nam Mỹ."),
        new("BR", "DE", "AGRICULTURE", "AGRITECH_PRECISION", 14.0, 5.4, "Brazil ➔ Đức (Cà phê, Quặng sắt, Đậu tương & Bột giấy)", "Cung ứng nông sản và nguyên liệu cho EU."),
        new("DE", "BR", "INDUSTRY", "BIOPHARMA", 15.5, 6.2, "Đức ➔ Brazil (Máy móc Công nghiệp, Dược phẩm & Hóa chất)", "Đầu tư công nghệ sản xuất tại Sao Paulo."),
        new("ZA", "DE", "INDUSTRY", "PRECISION_CNC", 13.5, 6.1, "Nam Phi ➔ Đức (Ô tô Xuất khẩu, Bạch kim & Quặng Mangan)", "Cứ điểm lắp ráp xe sang châu Phi xuất khẩu sang EU."),
        new("DE", "ZA", "INDUSTRY", "SOLAR_WIND", 11.0, 7.8, "Đức ➔ Nam Phi (Thiết bị Năng lượng Xanh & Máy móc)", "Tài chính khí hậu JETP và thiết bị công nghiệp."),
        new("MA", "US", "ENERGY", "EV_BATTERY_STORAGE", 8.2, 14.5, "Ma-rốc ➔ Hoa Kỳ (Pin LFP, Photphat & Linh kiện Hàng không)", "Hiệp định FTA hưởng ưu đãi IRA cho chuỗi pin xe điện."),
        new("NG", "US", "ENERGY", "SOLAR_WIND", 12.0, 6.8, "Nigeria ➔ Hoa Kỳ (Dầu thô Sạch & Dịch vụ Fintech)", "Thương mại năng lượng Đại Tây Dương."),
        new("KE", "US", "SERVICES", "FINTECH", 4.6, 11.8, "Kenya ➔ Hoa Kỳ (Dệt may AGOA, Nông sản & Công nghệ Số)", "Cửa ngõ công nghệ Đông Phi kết nối thị trường Mỹ."),
        new("CH", "CN", "HEALTHCARE", "BIOPHARMA", 36.0, 7.4, "Thụy Sĩ ➔ Trung Quốc (Dược phẩm, Đồng hồ Xa xỉ & Máy móc)", "Hiệp định FTA Thụy Sĩ - Trung Quốc."),
        new("CH", "GB", "ECONOMY", "DIGITAL_BANKING", 42.0, 6.1, "Thụy Sĩ ➔ Vương quốc Anh (Tài chính, Vàng & Dược phẩm)", "Liên kết hai trung tâm tài chính lớn nhất ngoài EU."),
        new("IT", "US", "INDUSTRY", "PRECISION_CNC", 74.0, 6.8, "Ý ➔ Hoa Kỳ (Máy móc, Dược phẩm, Thực phẩm & Hàng xa xỉ)", "Thị trường xuất khẩu ngoài EU lớn nhất của Ý."),
        new("ES", "MX", "SERVICES", "DIGITAL_BANKING", 14.5, 7.2, "Tây Ban Nha ➔ Mexico (Ngân hàng, Năng lượng Sạch & Viễn thông)", "Đầu tư tài chính và điện tái tạo tại Mỹ Latinh."),
        new("ES", "BR", "ENERGY", "SOLAR_WIND", 12.0, 8.1, "Tây Ban Nha ➔ Brazil (Điện gió, Viễn thông & Ngân hàng Santander)", "Đầu tư hạ tầng năng lượng và tài chính Nam Mỹ."),
        new("NL", "FR", "SERVICES", "SMART_COLD_LOGISTICS", 68.0, 4.9, "Hà Lan ➔ Pháp (Hóa chất, Nông sản & Logistics)", "Chuỗi thương mại Tây Âu."),
        new("PL", "GB", "SERVICES", "CLOUD_CYBER", 26.0, 8.4, "Ba Lan ➔ Vương quốc Anh (Phần mềm, Thực phẩm & Linh kiện)", "Hành lang dịch vụ số và lao động kỹ thuật."),
        new("SE", "US", "SCIENCE", "AI_AUTOMATION", 24.0, 8.9, "Thụy Điển ➔ Hoa Kỳ (Viễn thông 5G, Dược phẩm & Phần mềm)", "Đổi mới sáng tạo Bắc Âu vươn ra toàn cầu."),
        new("NO", "NL", "ENERGY", "SOLAR_WIND", 28.0, 5.9, "Na Uy ➔ Hà Lan (Khí đốt, Dầu thô & Cá hồi)", "Cung cấp năng lượng và hải sản cho vùng Benelux."),

        // ==================== v4.1: VỐN FDI, HẠ TẦNG & ĐẦU TƯ CÔNG NGHỆ HOA KỲ (US OUTBOUND) ====================
        new("US", "NL", "ECONOMY", "FINTECH", 142.0, 8.4, "Hoa Kỳ ➔ Hà Lan (Vốn FDI Holding EU, Data Center & Tài chính)", "Trung tâm điều phối vốn đầu tư trực tiếp lớn nhất của doanh nghiệp Hoa Kỳ tại Liên minh Châu Âu."),
        new("US", "GB", "ECONOMY", "FINTECH", 136.0, 7.8, "Hoa Kỳ ➔ Vương quốc Anh (Vốn FDI Tài chính, Quỹ Đầu tư & AI London)", "Điểm đến vốn đầu tư trực tiếp và công nghệ tài chính số 1 của Mỹ tại châu Âu."),
        new("US", "SG", "ECONOMY", "FINTECH", 128.0, 11.2, "Hoa Kỳ ➔ Singapore (Trung tâm Vốn FDI & Đám mây Châu Á-TBD)", "Trụ sở điều phối vốn FDI hơn 310 tỷ USD của các tập đoàn Mỹ cho toàn Đông Nam Á và Ấn Độ Dương."),
        new("US", "DE", "ECONOMY", "CLOUD_CYBER", 88.0, 7.5, "Hoa Kỳ ➔ Đức (Đầu tư FDI Công nghệ Cloud, Dược phẩm & Công nghiệp)", "Các dự án mở rộng trung tâm dữ liệu Microsoft/AWS, dược phẩm Eli Lilly và công nghiệp sạch tại Đức."),
        new("US", "JP", "ECONOMY", "AI_AUTOMATION", 76.0, 8.6, "Hoa Kỳ ➔ Nhật Bản (Vốn FDI Hạ tầng AI, Tài chính & Quốc phòng)", "Microsoft, Oracle, AWS rót hàng chục tỷ USD vào hạ tầng điện toán AI và dịch vụ tài chính tại Nhật Bản."),
        new("US", "AU", "ECONOMY", "EV_BATTERY_STORAGE", 74.0, 9.4, "Hoa Kỳ ➔ Úc (Đầu tư FDI Khoáng sản Lithium, LNG & Đám mây)", "Dòng vốn FDI dài hạn của Mỹ vào năng lượng LNG, đất hiếm/lithium pin EV và trung tâm dữ liệu Úc."),
        new("US", "IN", "ECONOMY", "AI_AUTOMATION", 68.0, 15.8, "Hoa Kỳ ➔ Ấn Độ (Đầu tư FDI Trung tâm R&D GCC, Apple & AI Cloud)", "Làn sóng vốn Mỹ mở rộng trung tâm kỹ thuật toàn cầu (GCC), lắp ráp iPhone và hạ tầng AI tại Bengaluru - Hyderabad."),
        new("US", "KR", "ECONOMY", "SEMICONDUCTOR", 54.0, 9.2, "Hoa Kỳ ➔ Hàn Quốc (Vốn FDI Công nghệ Chip, Đám mây & Tài chính)", "Liên minh đầu tư bán dẫn, dữ liệu đám mây và năng lượng sạch Mỹ - Hàn."),
        new("US", "VN", "ECONOMY", "SEMICONDUCTOR", 18.5, 16.4, "Hoa Kỳ ➔ Việt Nam (Vốn FDI Công nghệ cao, Bán dẫn & Tài chính)", "Dòng vốn đầu tư chiến lược của Intel, Amkor, NVIDIA, Apple, AES và quỹ đầu tư Mỹ vào hệ sinh thái công nghệ Việt Nam."),
        new("US", "FR", "ECONOMY", "AI_AUTOMATION", 58.0, 7.1, "Hoa Kỳ ➔ Pháp (Đầu tư FDI Trung tâm AI, Hàng không & Tài chính)", "Cam kết đầu tư hạ tầng AI, công nghệ sinh học và tài chính doanh nghiệp Mỹ tại Paris."),

        new("US", "MX", "CONSTRUCTION", "INDUSTRIAL_PARKS", 64.0, 12.8, "Hoa Kỳ ➔ Mexico (Đầu tư Hạ tầng Nearshoring, Đường ống Khí & KCN Bắc Mỹ)", "Tập đoàn Mỹ đầu tư mạng lưới nhà máy ô tô, KCN biên giới, đường ống khí Texas-Mexico và logistics USMCA."),
        new("US", "CA", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 72.0, 7.4, "Hoa Kỳ ➔ Canada (Hạ tầng Lưới điện Sạch, Khoáng sản Pin & Data Center)", "Đồng đầu tư hạ tầng năng lượng xuyên biên giới, khai thác khoáng sản chiến lược và trung tâm dữ liệu."),
        new("US", "PL", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 29.0, 14.6, "Hoa Kỳ ➔ Ba Lan (Hạ tầng Điện hạt nhân Westinghouse, Cloud & Logistics EU)", "Đầu tư dự án điện hạt nhân AP1000, trung tâm dữ liệu Google/Microsoft và hạ tầng an ninh Đông Âu."),
        new("US", "ID", "CONSTRUCTION", "SMART_URBAN", 22.0, 14.2, "Hoa Kỳ ➔ Indonesia (Đầu tư Hạ tầng Data Center AI Microsoft/AWS & Năng lượng)", "Hạ tầng trung tâm dữ liệu AI siêu quy mô tại Jakarta - Batam và chuyển dịch năng lượng JETP."),
        new("US", "AE", "CONSTRUCTION", "SMART_URBAN", 34.0, 15.4, "Hoa Kỳ ➔ UAE (Hạ tầng Siêu trung tâm AI Microsoft-G42 & Năng lượng Sạch)", "Liên doanh xây dựng hạ tầng điện toán AI, năng lượng hạt nhân/sạch và hàng không khu vực Vịnh."),
        new("US", "SA", "CONSTRUCTION", "SMART_URBAN", 31.0, 14.8, "Hoa Kỳ ➔ Ả Rập Xê Út (Hạ tầng Cloud AWS/Google, AI & Năng lượng Vision 2030)", "Đầu tư hạ tầng đám mây siêu quy mô, trung tâm AI và lưới điện thông minh tại Riyadh - NEOM."),
        new("US", "BR", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 28.0, 10.2, "Hoa Kỳ ➔ Brazil (Hạ tầng Data Center, Năng lượng Tái tạo & Cảng Nông sản)", "Đầu tư trung tâm dữ liệu khu vực Nam Mỹ, điện gió/mặt trời và chuỗi logistics xuất khẩu."),

        new("US", "TW", "SCIENCE", "SEMICONDUCTOR", 62.0, 17.5, "Hoa Kỳ ➔ Đài Loan (Đồng đầu tư Chip AI NVIDIA/Apple/AMD & Chuỗi Fab)", "Dòng vốn thiết kế chip, đơn đặt hàng wafer 2nm/3nm và thiết bị quang khắc/kiểm thử từ Mỹ sang Đài Loan."),
        new("US", "MY", "SCIENCE", "SEMICONDUCTOR", 26.0, 15.6, "Hoa Kỳ ➔ Malaysia (Đầu tư Nhà máy Chip Intel/Micron & Data Center AWS/Google)", "Cứ điểm đóng gói kiểm thử bán dẫn Penang và cụm Data Center AI Johor - Kuala Lumpur."),
        new("US", "TH", "SCIENCE", "CLOUD_CYBER", 19.0, 13.8, "Hoa Kỳ ➔ Thái Lan (Đầu tư Hạ tầng Đám mây AWS/Google & Công nghiệp Số)", "Xây dựng vùng đám mây khu vực Đông Nam Á và nhà máy linh kiện công nghệ cao."),

        // ==================== v4.1: FDI QUỐC TẾ PHÂN TÁN VÀO 13+ TỈNH/TP VIỆT NAM ====================
        // Hoa Kỳ -> 5 tỉnh/TP Việt Nam
        new("US", "VN-HCM", "SCIENCE", "AI_AUTOMATION", 6.8, 16.5, "Hoa Kỳ ➔ TP.HCM (Intel ATP, Trung tâm Tài chính & AI)", "Nhà máy lắp ráp kiểm thử chip Intel lớn nhất toàn cầu tại Khu CNC Thủ Đức cùng dòng vốn Fintech/AI."),
        new("US", "VN-HN", "SCIENCE", "CLOUD_CYBER", 5.2, 18.4, "Hoa Kỳ ➔ Hà Nội (Trung tâm R&D AI NVIDIA, AWS & Cloud)", "Hợp tác trung tâm R&D AI NVIDIA, đám mây doanh nghiệp và đào tạo kỹ sư vi mạch khu vực Hòa Lạc - Cầu Giấy."),
        new("US", "VN-BN", "INDUSTRY", "SEMICONDUCTOR", 3.6, 19.2, "Hoa Kỳ ➔ Bắc Ninh (Nhà máy Bán dẫn Amkor & Chuỗi cung ứng Apple)", "Tổ hợp đóng gói kiểm thử bán dẫn Amkor tại Yên Phong II-C và mở rộng chuỗi đối tác Apple."),
        new("US", "VN-DN", "SCIENCE", "SEMICONDUCTOR", 2.4, 17.8, "Hoa Kỳ ➔ Đà Nẵng (Thiết kế Vi mạch Synopsys/Marvell & Công viên Phần mềm)", "Đầu tư trung tâm thiết kế vi mạch, phần mềm nhúng và Khu Thương mại Tự do Đà Nẵng."),
        new("US", "VN-VT", "ENERGY", "SMART_COLD_LOGISTICS", 3.2, 13.6, "Hoa Kỳ ➔ Bà Rịa–Vũng Tàu (Tuyến Tàu mẹ Cảng Cái Mép trực tiếp Mỹ & LNG)", "Hành lang logistics trực tiếp Cái Mép - Bờ Tây/Bờ Đông Hoa Kỳ và hợp tác hạ tầng khí LNG."),

        // Hàn Quốc -> 6 tỉnh/TP Việt Nam
        new("KR", "VN-BN", "SCIENCE", "SEMICONDUCTOR", 19.5, 10.4, "Hàn Quốc ➔ Bắc Ninh (Tổ hợp Samsung SEV, Amkor & Điện tử)", "Cứ điểm sản xuất điện tử, màn hình và bán dẫn lớn nhất của FDI Hàn Quốc tại Việt Nam."),
        new("KR", "VN-TN", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 11.4, 9.2, "Hàn Quốc ➔ Thái Nguyên (Tổ hợp Samsung SEVT & Linh kiện)", "Nhà máy sản xuất điện thoại thông minh và bo mạch chủ lực xuất khẩu toàn cầu tại Phổ Yên."),
        new("KR", "VN-HP", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 12.2, 11.6, "Hàn Quốc ➔ Hải Phòng (Tổ hợp LG Display, LG Innotek & Cảng biển)", "Cụm sản xuất màn hình OLED, module camera và thiết bị điện tử tại KCN Tràng Duệ."),
        new("KR", "VN-DNA", "INDUSTRY", "PRECISION_CNC", 5.8, 9.5, "Hàn Quốc ➔ Đồng Nai (Hyosung Vật liệu Mới, Dệt kỹ thuật & Phụ trợ)", "Đầu tư sản xuất sợi công nghiệp, hóa chất kỹ thuật và công nghiệp hỗ trợ phía Nam."),
        new("KR", "VN-HN", "ECONOMY", "FINTECH", 4.6, 11.2, "Hàn Quốc ➔ Hà Nội (Trung tâm Samsung R&D & Ngân hàng Shinhan/Woori)", "Trung tâm R&D lớn nhất Đông Nam Á của Samsung tại Tây Hồ Tây và hệ sinh thái tài chính Hàn Quốc."),
        new("KR", "VN-KH", "CONSTRUCTION", "SMART_URBAN", 3.2, 11.4, "Hàn Quốc ➔ Khánh Hòa (Đóng tàu Hyundai, Kinh tế Biển & KKT Vân Phong)", "Hạ tầng cảng nước sâu Vân Phong, công nghiệp đóng tàu và du lịch nghỉ dưỡng quốc tế."),

        // Nhật Bản -> 5 tỉnh/TP Việt Nam
        new("JP", "VN-HN", "CONSTRUCTION", "SMART_URBAN", 8.6, 8.8, "Nhật Bản ➔ Hà Nội (Thành phố Thông minh Bắc Hà Nội, Metro & KCN Thăng Long)", "Liên doanh Sumitomo - BRG phát triển đô thị thông minh, ODA giao thông và sản xuất chính xác."),
        new("JP", "VN-HP", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 6.4, 9.6, "Nhật Bản ➔ Hải Phòng (Cảng nước sâu Lạch Huyện & KCN Nomura)", "Vốn ODA và doanh nghiệp Nhật phát triển cửa ngõ hàng hải miền Bắc và linh kiện ô tô."),
        new("JP", "VN-BD", "INDUSTRY", "PRECISION_CNC", 5.9, 8.4, "Nhật Bản ➔ Bình Dương (Đô thị Tokyu, Cơ khí Chính xác & KCN Xanh)", "Mở rộng sản xuất linh kiện điện tử, cơ khí chính xác và phát triển đô thị TOD Thành phố mới Bình Dương."),
        new("JP", "VN-DNA", "INDUSTRY", "INDUSTRIAL_ROBOTICS", 5.5, 8.2, "Nhật Bản ➔ Đồng Nai (KCN Long Đức, Amata & Công nghiệp Phụ trợ)", "Cụm nhà máy vệ tinh cơ khí chính xác, linh kiện ô tô và tự động hóa của doanh nghiệp Nhật."),
        new("JP", "VN-HCM", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 7.4, 9.1, "Nhật Bản ➔ TP.HCM (Hạ tầng Metro số 1, Tài chính & Y tế Công nghệ cao)", "Vốn ODA hạ tầng đường sắt đô thị, đầu tư tài chính chiến lược và dịch vụ y tế chất lượng cao."),

        // Singapore -> 6 tỉnh/TP Việt Nam
        new("SG", "VN-HCM", "ECONOMY", "FINTECH", 9.8, 13.2, "Singapore ➔ TP.HCM (Vốn FDI Tài chính, Data Center & BĐS Thương mại)", "Dòng vốn quỹ đầu tư Singapore vào trung tâm tài chính Thủ Thiêm, trung tâm dữ liệu và thương mại."),
        new("SG", "VN-BD", "CONSTRUCTION", "INDUSTRIAL_PARKS", 8.4, 12.6, "Singapore ➔ Bình Dương (Hệ sinh thái KCN Xanh VSIP & Logistics)", "Chuỗi khu công nghiệp VSIP chuẩn xanh, trung hòa carbon và kho vận thông minh."),
        new("SG", "VN-HP", "CONSTRUCTION", "INDUSTRIAL_PARKS", 4.8, 11.4, "Singapore ➔ Hải Phòng (VSIP Thủy Nguyên & Logistics Hàng hải)", "Khu đô thị công nghiệp VSIP và kết nối cảng trung chuyển quốc tế Singapore - Hải Phòng."),
        new("SG", "VN-BN", "CONSTRUCTION", "INDUSTRIAL_PARKS", 4.5, 11.8, "Singapore ➔ Bắc Ninh (VSIP Bắc Ninh & Trung tâm Kho vận Công nghệ cao)", "Hạ tầng KCN phục vụ trực tiếp chuỗi cung ứng điện tử và bán dẫn phía Bắc."),
        new("SG", "VN-DN", "ECONOMY", "DIGITAL_BANKING", 3.1, 14.2, "Singapore ➔ Đà Nẵng (Hạ tầng Số, Khu TM Tự do & Du lịch Quốc tế)", "Đầu tư trung tâm dữ liệu, đổi mới sáng tạo và phát triển dịch vụ logistics miền Trung."),
        new("SG", "VN-CT", "CONSTRUCTION", "INDUSTRIAL_PARKS", 2.4, 15.1, "Singapore ➔ Cần Thơ (VSIP Cần Thơ & Chuỗi Nông sản Xanh ĐBSCL)", "Khu công nghiệp xanh trọng điểm đầu tiên của VSIP tại vùng Đồng bằng sông Cửu Long."),

        // Đài Loan -> 5 tỉnh/TP Việt Nam
        new("TW", "VN-BG", "SCIENCE", "SEMICONDUCTOR", 8.6, 16.8, "Đài Loan ➔ Bắc Giang (Foxconn AI Server & Chuỗi Điện tử Apple)", "Mở rộng tổ hợp sản xuất máy chủ AI, MacBook/iPad và linh kiện mạng công suất lớn."),
        new("TW", "VN-BN", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 6.4, 14.2, "Đài Loan ➔ Bắc Ninh (Foxconn/Goertek Bo mạch PCB & Thiết bị Thông minh)", "Dây chuyền lắp ráp thiết bị thông minh, bo mạch in và phụ kiện công nghệ cao."),
        new("TW", "VN-HP", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 4.9, 13.5, "Đài Loan ➔ Hải Phòng (Pegatron Điện tử, Ô tô Điện & Deep C)", "Nhà máy sản xuất thiết bị điện tử, linh kiện xe điện và cụm công nghiệp cảng biển."),
        new("TW", "VN-QN", "INDUSTRY", "SOLAR_WIND", 3.8, 15.4, "Đài Loan ➔ Quảng Ninh (Foxconn KCN Sông Khoai & Linh kiện Quang điện)", "Tổ hợp sản xuất bảng mạch thông minh và thiết bị giải trí tại KKT ven biển Quảng Yên."),
        new("TW", "VN-DNA", "INDUSTRY", "PRECISION_CNC", 3.6, 9.8, "Đài Loan ➔ Đồng Nai (Công nghiệp Phụ trợ, Hóa chất Sạch & Bao bì)", "Mạng lưới nhà máy công nghiệp hỗ trợ lâu đời đang chuyển đổi tự động hóa xanh."),

        // Trung Quốc -> 6 tỉnh/TP Việt Nam
        new("CN", "VN-BG", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 7.4, 15.2, "Trung Quốc ➔ Bắc Giang (Luxshare-ICT, JA Solar & Chuỗi Điện tử)", "Đầu tư nhà máy lắp ráp thiết bị thông minh và pin mặt trời tại KCN Quang Châu - Vân Trung."),
        new("CN", "VN-BN", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 6.8, 13.8, "Trung Quốc ➔ Bắc Ninh (Goertek/AAC Linh kiện Âm thanh & Thực tế ảo)", "Chuỗi cung ứng linh kiện tai nghe, kính AR/VR và thiết bị đeo thông minh."),
        new("CN", "VN-QN", "ENERGY", "SOLAR_WIND", 5.2, 16.1, "Trung Quốc ➔ Quảng Ninh (JinkoSolar Tấm pin Mặt trời & KCN Ven biển)", "Tổ hợp sản xuất tấm tế bào quang điện quy mô lớn hướng tới xuất khẩu."),
        new("CN", "VN-HP", "CONSTRUCTION", "INDUSTRIAL_PARKS", 5.9, 12.4, "Trung Quốc ➔ Hải Phòng (KCN An Dương/Deep C, Lốp xe & Cơ khí)", "Đầu tư hạ tầng KCN, nhà máy lốp xe xuất khẩu và thiết bị cơ khí cảng biển."),
        new("CN", "VN-BD", "INDUSTRY", "INDUSTRIAL_PARKS", 6.4, 11.5, "Trung Quốc ➔ Bình Dương (Cơ khí, Nội thất Xuất khẩu & Nguyên phụ liệu)", "Cụm nhà máy phụ trợ nội thất, điện gia dụng và thiết bị công nghiệp phía Nam."),
        new("CN", "VN-LA", "CONSTRUCTION", "INDUSTRIAL_PARKS", 3.9, 13.4, "Trung Quốc ➔ Long An (KCN Phụ trợ & Năng lượng Sạch cửa ngõ ĐBSCL)", "Đầu tư nhà xưởng sản xuất vật liệu mới, bao bì và linh kiện công nghiệp nhẹ."),

        // EU (DE/NL), Thái Lan & UAE -> các tỉnh/TP Việt Nam
        new("DE", "VN-HCM", "ECONOMY", "FINTECH", 4.2, 11.6, "Đức/EU ➔ TP.HCM (Tài chính Xanh, Siemens/Bosch & Công nghiệp 4.0)", "Vốn đầu tư công nghệ công nghiệp 4.0, trung tâm R&D Bosch và tài chính xanh EU."),
        new("TH", "VN-VT", "INDUSTRY", "GREEN_MATERIALS", 5.4, 10.8, "Thái Lan ➔ Bà Rịa–Vũng Tàu (Tổ hợp Hóa dầu Long Sơn SCG & Năng lượng)", "Siêu dự án hóa dầu quy mô 5,4 tỷ USD và chuỗi vật liệu nhựa kỹ thuật xuất khẩu."),
        new("NL", "VN-VT", "CONSTRUCTION", "SMART_COLD_LOGISTICS", 3.4, 12.2, "Hà Lan/EU ➔ Bà Rịa–Vũng Tàu (Kinh tế Biển, Cảng Xanh Cái Mép & Điện gió)", "Hợp tác phát triển cảng biển thông minh, hạ tầng chống biến đổi khí hậu và điện gió ngoài khơi."),
        new("AE", "VN-DN", "SERVICES", "SMART_COLD_LOGISTICS", 2.8, 16.4, "UAE ➔ Đà Nẵng (Khu TM Tự do, Hàng không & Quỹ Đầu tư CEPA)", "Kết nối quỹ đầu tư Trung Đông vào logistics hàng không và trung tâm dịch vụ miền Trung."),

        // Tuyến Nội địa Việt Nam mở rộng (VN-* -> VN-*)
        new("VN-HN", "VN-BG", "INDUSTRY", "SEMICONDUCTOR", 28.0, 14.5, "Hà Nội ➔ Bắc Giang (Vành đai Lắp ráp AI & Linh kiện Phía Bắc)", "Kết nối kỹ sư, logistics và vốn từ Hà Nội sang tổ hợp công nghiệp Bắc Giang."),
        new("VN-HN", "VN-TN", "INDUSTRY", "ELECTRONICS_ASSEMBLY", 24.0, 11.2, "Hà Nội ➔ Thái Nguyên (Hành lang Điện tử Phổ Yên - Nội Bài)", "Kết nối xuất khẩu hàng không sân bay Nội Bài với cụm nhà máy điện tử Thái Nguyên."),
        new("VN-HP", "VN-QN", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 22.0, 12.6, "Hải Phòng ➔ Quảng Ninh (Trục Cao tốc Ven biển & Cảng Cái Lân - Lạch Huyện)", "Hành lang kinh tế biển và chuỗi khu kinh tế ven biển lớn nhất miền Bắc."),
        new("VN-HCM", "VN-DNA", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 42.0, 14.8, "TP.HCM ➔ Đồng Nai (Trục Sân bay Quốc tế Long Thành & Vành đai 3)", "Hạ tầng kết nối siêu sân bay Long Thành với trung tâm kinh tế TP.HCM."),
        new("VN-HCM", "VN-VT", "SERVICES", "SMART_COLD_LOGISTICS", 36.0, 13.4, "TP.HCM ➔ Bà Rịa–Vũng Tàu (Hành lang Cảng nước sâu Cái Mép - Thị Vải)", "Tuyến trung chuyển container xuất khẩu trực tiếp đi Mỹ và Châu Âu của vùng Đông Nam Bộ."),
        new("VN-HCM", "VN-LA", "CONSTRUCTION", "INDUSTRIAL_PARKS", 21.0, 12.1, "TP.HCM ➔ Long An (Cửa ngõ KCN Xanh & Kết nối ĐBSCL)", "Giãn dân công nghiệp, kho vận lạnh và kết nối vành đai 3 - 4 phía Tây Nam."),
        new("VN-BD", "VN-DNA", "INDUSTRY", "INDUSTRIAL_PARKS", 31.0, 10.9, "Bình Dương ➔ Đồng Nai (Vành đai Công nghiệp Đông Nam Bộ)", "Liên kết chuỗi cung ứng sản xuất phụ trợ và vận tải hàng hóa liên KCN."),

        // ==================== v4.1: HẠ TẦNG BRI / NEARSHORING TRUNG QUỐC & ĐA CỰC EU/JP/KR ====================
        new("CN", "ID", "CONSTRUCTION", "INDUSTRIAL_PARKS", 24.0, 14.6, "Trung Quốc ➔ Indonesia (Đường sắt Cao tốc Whoosh, KCN Niken Morowali & Pin EV)", "Đầu tư hạ tầng đường sắt cao tốc, cụm luyện kim niken và chuỗi pin xe điện lớn nhất ASEAN."),
        new("CN", "TH", "CONSTRUCTION", "INDUSTRIAL_PARKS", 14.5, 14.2, "Trung Quốc ➔ Thái Lan (Hành lang EEC Rayong, Nhà máy EV BYD/Changan & Đường sắt)", "Đầu tư nhà máy sản xuất ô tô điện, pin và hạ tầng kết nối hành lang kinh tế phía Đông Thái Lan."),
        new("CN", "MY", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 18.0, 11.8, "Trung Quốc ➔ Malaysia (Đường sắt Bờ Đông ECRL, Cảng Kuantan & KCN)", "Hạ tầng đường sắt nối bờ Đông - bờ Tây bán đảo Mã Lai và khu công nghiệp song phương."),
        new("CN", "MX", "CONSTRUCTION", "INDUSTRIAL_PARKS", 16.5, 13.8, "Trung Quốc ➔ Mexico (KCN Hofusan Monterrey & Nhà máy Phụ tùng Nearshoring)", "Doanh nghiệp sản xuất Trung Quốc đầu tư khu công nghiệp tại Nuevo León phục vụ chuỗi cung ứng Bắc Mỹ."),
        new("CN", "BR", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 19.5, 12.4, "Trung Quốc ➔ Brazil (Lưới điện Cao thế State Grid, Cảng biển & Nhà máy BYD Bahia)", "Đầu tư truyền tải điện cao áp, hạ tầng cảng xuất khẩu nông sản và tổ hợp xe điện tại Brazil."),
        new("CN", "AE", "CONSTRUCTION", "SMART_URBAN", 21.0, 15.2, "Trung Quốc ➔ UAE (Hạ tầng Điện mặt trời Al Dhafra, Cảng Khalifa & 5G)", "Xây dựng nhà máy điện mặt trời siêu quy mô, bến container tự động hóa và mạng viễn thông."),
        new("CN", "EG", "CONSTRUCTION", "SMART_URBAN", 12.0, 13.1, "Trung Quốc ➔ Ai Cập (Thủ đô Hành chính Mới CBD & KCN TEDA Kênh đào Suez)", "Đầu tư khu trung tâm tài chính CBD và khu hợp tác kinh tế - công nghiệp ven kênh đào Suez."),
        new("CN", "NG", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 11.5, 11.6, "Trung Quốc ➔ Nigeria (Cảng nước sâu Lekki, Đường sắt Lagos-Ibadan & Điện lực)", "Hạ tầng cảng biển nước sâu hiện đại và đường sắt kết nối trung tâm kinh tế Tây Phi."),
        new("CN", "KE", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 7.2, 10.4, "Trung Quốc ➔ Kenya (Đường sắt SGR Mombasa-Nairobi & Cao tốc Đô thị)", "Tuyến đường sắt khổ tiêu chuẩn nối cảng Mombasa vào nội địa Đông Phi."),
        new("CN", "PL", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 9.8, 11.2, "Trung Quốc ➔ Ba Lan/EU (Cửa ngõ Đường sắt Á-Âu & Chuỗi Pin EV Châu Âu)", "Hạ tầng trung chuyển container đường sắt xuyên lục địa và kho vận chuỗi pin châu Âu."),

        // Cân bằng đa cực EU / Nhật Bản / Hàn Quốc / Singapore trong Hạ tầng & Vốn FDI
        new("DE", "PL", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 34.0, 8.6, "Đức ➔ Ba Lan (Hạ tầng Đường sắt EU, Kho vận & Nhà máy Pin)", "Đầu tư kết nối giao thông xuyên Âu TEN-T và chuỗi khu công nghiệp xanh Đông Âu."),
        new("DE", "US", "ECONOMY", "FINTECH", 96.0, 6.4, "Đức ➔ Hoa Kỳ (Vốn FDI Công nghiệp Sạch, Ô tô & Hóa chất IRA)", "Dòng vốn đầu tư trực tiếp của tập đoàn công nghiệp Đức mở rộng nhà máy tại Hoa Kỳ."),
        new("JP", "ID", "CONSTRUCTION", "INFRASTRUCTURE_HIGHWAY", 21.0, 10.4, "Nhật Bản ➔ Indonesia (Metro Jakarta MRT, Cảng Patimban & Năng lượng AZEC)", "Vốn ODA và đầu tư hạ tầng đường sắt đô thị, cảng biển chiến lược tại Indonesia."),
        new("JP", "US", "ECONOMY", "FINTECH", 118.0, 7.2, "Nhật Bản ➔ Hoa Kỳ (Vốn FDI Tài chính, Thép, Ô tô & AI SoftBank)", "Nhật Bản là nhà đầu tư FDI song phương hàng đầu vào hạ tầng tài chính và công nghệ tại Mỹ."),
        new("KR", "US", "CONSTRUCTION", "INDUSTRIAL_PARKS", 48.0, 15.8, "Hàn Quốc ➔ Hoa Kỳ (KCN Nhà máy Chip Samsung Texas & Pin EV Georgia)", "Đầu tư xây dựng siêu tổ hợp bán dẫn Taylor và nhà máy pin xe điện quy mô lớn tại Mỹ."),
        new("SG", "ID", "CONSTRUCTION", "INDUSTRIAL_PARKS", 26.0, 13.4, "Singapore ➔ Indonesia (KCN Batam - Bintan & Hạ tầng Data Center Xanh)", "Phát triển khu công nghiệp công nghệ cao và cụm trung tâm dữ liệu năng lượng sạch.")
    };

    private static async Task BatchInsertAsync<T>(AppDbContext db, List<T> items, int chunkSize, CancellationToken ct) where T : class
    {
        if (items.Count == 0) return;

        var idProp = typeof(T).GetProperty("Id");
        var resetIntId = idProp != null && idProp.PropertyType == typeof(int) && idProp.CanWrite;
        var strategy = db.Database.CreateExecutionStrategy();
        var attempt = 0;

        await strategy.ExecuteAsync(async () =>
        {
            if (attempt++ > 0)
            {
                db.ChangeTracker.Clear();
                if (resetIntId)
                {
                    foreach (var item in items)
                    {
                        idProp!.SetValue(item, 0);
                    }
                }
            }

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            for (int i = 0; i < items.Count; i += chunkSize)
            {
                var chunk = items.Skip(i).Take(chunkSize);
                db.Set<T>().AddRange(chunk);
                await db.SaveChangesAsync(ct);
                db.ChangeTracker.Clear();
            }
            await tx.CommitAsync(ct);
        });
    }
}
