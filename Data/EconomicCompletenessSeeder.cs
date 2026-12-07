using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Data;

/// <summary>
/// Bộ khởi tạo hoàn thiện dữ liệu kinh tế vĩ mô v5.1 (100% idempotent cho cả Neon PostgreSQL hiện hữu và SQLite mới):
/// - Đảm bảo Ngành thứ 9: TRANSPORT (Vận tải &amp; Logistics)
/// - Bổ sung 17 phân ngành ISIC/GICS còn thiếu (28 -&gt; 45 phân ngành)
/// - Nạp chỉ số SectorAnnualMetrics cho TRANSPORT trên Toàn cầu, 46 quốc gia &amp; các tỉnh trọng điểm VN
/// - Nạp chỉ số SubIndustryMetrics cho 17 phân ngành mới (2026 &amp; 2036) kèm cân bằng tỷ trọng 100%
/// - Nạp 25 hành lang Vận tải Biển, Hàng không Air Cargo, Đường sắt Liên vận, Cảng &amp; Chặng cuối (2010–2036)
/// - Nạp 14 sản phẩm kinh tế chiến lược mới (tổng danh mục 94+ sản phẩm)
/// </summary>
public static class EconomicCompletenessSeeder
{
    private static readonly int[] TransportMetricYears =
    {
        1986, 2000, 2010, 2015, 2020, 2024, 2026, 2031, 2036
    };

    private static readonly int[] CorridorYears =
    {
        2010, 2020, 2026, 2031, 2036
    };

    private static readonly string[] CoreVnProvinceCodes =
    {
        "VN-HN", "VN-HCM", "VN-DN", "VN-HP", "VN-CT", "VN-BD", "VN-BN", "VN-KH",
        "VN-TN", "VN-BG", "VN-QN", "VN-DNA", "VN-VT", "VN-LA"
    };

    private static readonly string[] KeySubMetricCountries =
    {
        "WORLD", "VN", "US", "CN", "RU", "DE", "JP", "KR", "SG", "IN", "MX", "BR", "AE", "SA", "AU", "GB", "NL"
    };

    private static readonly Dictionary<string, double> TransportGdpShareByGeo = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SG"] = 11.5,
        ["NL"] = 9.8,
        ["AE"] = 9.5,
        ["EG"] = 8.4,
        ["MY"] = 8.2,
        ["KZ"] = 7.8,
        ["PL"] = 7.5,
        ["VN"] = 7.4,
        ["TR"] = 7.4,
        ["QA"] = 7.2,
        ["RU"] = 6.9,
        ["CN"] = 6.8,
        ["TH"] = 6.8,
        ["KR"] = 6.6,
        ["WORLD"] = 6.6,
        ["ID"] = 6.5,
        ["MX"] = 6.5,
        ["DE"] = 6.4,
        ["IN"] = 6.4,
        ["AU"] = 6.2,
        ["SA"] = 6.2,
        ["US"] = 5.9,
        ["JP"] = 5.8,
        ["GB"] = 5.8,
        ["FR"] = 5.7,
        ["BR"] = 5.6
    };

    /// <summary>
    /// Chạy toàn bộ bước hoàn thiện dữ liệu v5.1 một cách an toàn và idempotent.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        await EnsureTransportSectorAndSubIndustriesAsync(db, ct);

        var nodes = await db.GeoNodes.AsNoTracking().ToListAsync(ct);
        var nodeMap = nodes.ToDictionary(x => x.Code, StringComparer.OrdinalIgnoreCase);

        await EnsureTransportAnnualMetricsAsync(db, nodeMap, ct);
        await EnsureNewSubIndustryMetricsAsync(db, nodeMap, ct);
        await EnsureTransportCorridorsAsync(db, nodeMap, ct);
        await EnsureCompletenessProductsAsync(db, ct);
    }

    /// <summary>
    /// Đảm bảo Ngành thứ 9 TRANSPORT và đủ 17 phân ngành mới tồn tại trước khi tính toán chỉ số.
    /// </summary>
    public static async Task EnsureTransportSectorAndSubIndustriesAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (!await db.Sectors.AsNoTracking().AnyAsync(s => s.Code == "TRANSPORT", ct))
        {
            db.Sectors.Add(new Sector
            {
                Code = "TRANSPORT",
                Name = "Vận tải & Logistics",
                ColorHex = "#06b6d4",
                IconKey = "truck",
                Description = "Vận tải biển, hàng không air cargo, đường sắt liên vận, vận tải đường bộ/chặng cuối, cảng nước sâu & chuỗi cung ứng 3PL/4PL.",
                IsServiceDriver = true
            });
            await db.SaveChangesAsync(ct);
        }

        var existingSubCodes = (await db.SubIndustries.AsNoTracking()
            .Select(x => x.Code)
            .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missingSubs = BuildAdditionalSubIndustries()
            .Where(s => !existingSubCodes.Contains(s.Code))
            .ToList();

        if (missingSubs.Count > 0)
        {
            db.SubIndustries.AddRange(missingSubs);
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Danh sách chuẩn 17 phân ngành bổ sung (5 phân ngành TRANSPORT + 12 phân ngành toàn cầu còn thiếu).
    /// </summary>
    public static List<SubIndustry> BuildAdditionalSubIndustries() => new()
    {
        // TRANSPORT (5)
        new()
        {
            Code = "MARITIME_SHIPPING",
            SectorCode = "TRANSPORT",
            Name = "Vận tải Biển, Container & Điểm nghẽn Hàng hải",
            Description = "Tuyến tàu container xuyên đại dương qua eo biển Malacca, kênh đào Suez/Biển Đỏ, Panama, Hormuz; chỉ số cước SCFI/Baltic Dry và đội tàu chạy methanol/amoniac xanh chuẩn IMO.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 82,
            AutomationRiskPct = 18,
            MaturityStage = "Growing",
            AvgMarginPct = 26,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "AVIATION_AIRCARGO",
            SectorCode = "TRANSPORT",
            Name = "Vận tải Hàng không & Air Cargo Chuyên dụng",
            Description = "Đội bay chở hàng chuyên dụng (freighter) vận chuyển chip bán dẫn, máy chủ AI, dược phẩm chuỗi lạnh và bưu kiện TMĐT xuyên biên giới qua các hub Changi, Hồng Kông, Memphis, Long Thành.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 76,
            AutomationRiskPct = 20,
            MaturityStage = "Growing",
            AvgMarginPct = 22,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "RAIL_FREIGHT",
            SectorCode = "TRANSPORT",
            Name = "Đường sắt Liên vận & Cao tốc Chở hàng",
            Description = "Tuyến đường sắt liên vận Á–Âu, trục Côn Minh–Lào–Thái, hành lang Bắc–Nam INSTC và đường sắt khổ tiêu chuẩn Lào Cai–Hà Nội–Hải Phòng / Bắc–Nam Việt Nam.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 90,
            AutomationRiskPct = 15,
            MaturityStage = "Emerging",
            AvgMarginPct = 21,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "ROAD_LASTMILE_EV",
            SectorCode = "TRANSPORT",
            Name = "Vận tải Đường bộ, Xe tải Điện & Chặng cuối",
            Description = "Đội xe tải thương mại chạy điện/hydro, xe đầu kéo tự hành, hệ thống phân loại tự động và giao nhận chặng cuối siêu tốc 2 giờ.",
            CapitalIntensity = "Trung bình",
            PolicySensitivity = 64,
            AutomationRiskPct = 32,
            MaturityStage = "Growing",
            AvgMarginPct = 19,
            EntryBarrier = "Trung bình"
        },
        new()
        {
            Code = "PORT_ICD_3PL",
            SectorCode = "TRANSPORT",
            Name = "Cảng Nước sâu, Cảng Cạn ICD, Kho Ngoại quan & 3PL/4PL",
            Description = "Siêu cảng nước sâu tự động hóa Cái Mép–Thị Vải, Lạch Huyện, Tuas Singapore, Rotterdam; cảng cạn ICD, kho ngoại quan thông minh và hải quan số.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 84,
            AutomationRiskPct = 22,
            MaturityStage = "Growing",
            AvgMarginPct = 31,
            EntryBarrier = "Cao"
        },

        // 12 phân ngành còn thiếu trên 8 nhóm ngành hiện hữu
        new()
        {
            Code = "CRITICAL_MINERALS",
            SectorCode = "INDUSTRY",
            Name = "Khai khoáng Chiến lược (Đất hiếm, Lithium, Đồng, Niken)",
            Description = "Khai thác và tinh luyện đất hiếm, lithium, đồng lưới điện AI, niken pin xe điện và coban phục vụ chuyển đổi năng lượng và công nghiệp quốc phòng.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 88,
            AutomationRiskPct = 16,
            MaturityStage = "Growing",
            AvgMarginPct = 36,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "PETROCHEM_METALS",
            SectorCode = "INDUSTRY",
            Name = "Hóa dầu, Luyện kim & Vật liệu Công nghiệp Cơ bản",
            Description = "Tổ hợp lọc hóa dầu tích hợp nhựa kỹ thuật, luyện thép xanh DRI, nhôm điện phân năng lượng sạch và hóa chất công nghiệp nền tảng.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 74,
            AutomationRiskPct = 24,
            MaturityStage = "Mature",
            AvgMarginPct = 18,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "AEROSPACE_DEFENSE",
            SectorCode = "SCIENCE",
            Name = "Hàng không Vũ trụ, Quốc phòng & Vệ tinh LEO/UAV",
            Description = "Chòm sao vệ tinh quỹ đạo thấp LEO, tên lửa phóng tái sử dụng, UAV công nghiệp/quốc phòng tự hành và hệ thống radar điện tử.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 94,
            AutomationRiskPct = 14,
            MaturityStage = "Emerging",
            AvgMarginPct = 34,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "TELECOM_SUBSEA",
            SectorCode = "SCIENCE",
            Name = "Viễn thông 5G/6G & Hạ tầng Cáp quang Biển",
            Description = "Tuyến cáp quang biển xuyên đại dương, mạng lõi 5G Advanced/6G tích hợp vệ tinh và trạm cập bờ kết nối các cụm trung tâm dữ liệu AI.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 85,
            AutomationRiskPct = 17,
            MaturityStage = "Growing",
            AvgMarginPct = 33,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "MODERN_RETAIL_FMCG",
            SectorCode = "SERVICES",
            Name = "Bán lẻ Hiện đại, FMCG & Chuỗi F&B Nhượng quyền",
            Description = "Hệ thống siêu thị mini, bán lẻ đa kênh O2O, hàng tiêu dùng nhanh FMCG và chuỗi ẩm thực nhượng quyền chuẩn hóa chuỗi cung ứng.",
            CapitalIntensity = "Trung bình",
            PolicySensitivity = 52,
            AutomationRiskPct = 26,
            MaturityStage = "Growing",
            AvgMarginPct = 23,
            EntryBarrier = "Trung bình"
        },
        new()
        {
            Code = "CREATIVE_GAMING_IP",
            SectorCode = "SERVICES",
            Name = "Kinh tế Sáng tạo, Truyền thông, Gaming & Bản quyền IP",
            Description = "Phát triển game di động/PC toàn cầu, hoạt hình số, âm nhạc, nội dung AI tạo sinh và khai thác bản quyền sở hữu trí tuệ xuyên biên giới.",
            CapitalIntensity = "Thấp",
            PolicySensitivity = 48,
            AutomationRiskPct = 29,
            MaturityStage = "Emerging",
            AvgMarginPct = 42,
            EntryBarrier = "Thấp"
        },
        new()
        {
            Code = "DEMOGRAPHICS_LABOR",
            SectorCode = "SERVICES",
            Name = "Thị trường Lao động, Già hóa Dân số & Dòng Kiều hối",
            Description = "Dịch vụ cung ứng nhân lực kỹ thuật cao xuyên biên giới, chuyển dịch nhân khẩu học, đào tạo lại nghề nghiệp và kênh kiều hối tiêu dùng.",
            CapitalIntensity = "Thấp",
            PolicySensitivity = 72,
            AutomationRiskPct = 19,
            MaturityStage = "Growing",
            AvgMarginPct = 24,
            EntryBarrier = "Thấp"
        },
        new()
        {
            Code = "INSURANCE_REITS",
            SectorCode = "ECONOMY",
            Name = "Bảo hiểm Rủi ro, Quỹ REITs & Chu kỳ BĐS Nhà ở/Thương mại",
            Description = "Bảo hiểm tham số rủi ro khí hậu/hàng hải, quỹ tín thác bất động sản REITs logistics/Data Center và quản trị chu kỳ tín dụng BĐS.",
            CapitalIntensity = "Cao",
            PolicySensitivity = 78,
            AutomationRiskPct = 23,
            MaturityStage = "Mature",
            AvgMarginPct = 29,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "SOVEREIGN_MONETARY",
            SectorCode = "ECONOMY",
            Name = "Chính sách Tiền tệ, Trái phiếu Chính phủ & Tỷ giá FX",
            Description = "Cơ chế truyền dẫn lãi suất Fed/ECB/BoJ/PBoC/NHNN, thị trường trái phiếu chính phủ, dự trữ ngoại hối, nợ công và phòng vệ tỷ giá FX.",
            CapitalIntensity = "Cao",
            PolicySensitivity = 96,
            AutomationRiskPct = 21,
            MaturityStage = "Mature",
            AvgMarginPct = 25,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "GEOPOLITICAL_TRADE",
            SectorCode = "ECONOMY",
            Name = "Thuế quan, Quy tắc Xuất xứ (ROO), EU CBAM & Friend-shoring",
            Description = "Tư vấn tuân thủ thuế quan đối ứng, chứng nhận quy tắc xuất xứ ROO chống chuyển tải, cơ chế điều chỉnh biên giới carbon EU CBAM và tái định vị China+1.",
            CapitalIntensity = "Thấp",
            PolicySensitivity = 95,
            AutomationRiskPct = 20,
            MaturityStage = "Emerging",
            AvgMarginPct = 31,
            EntryBarrier = "Trung bình"
        },
        new()
        {
            Code = "NUCLEAR_HYDROGEN",
            SectorCode = "ENERGY",
            Name = "Điện Hạt nhân Thế hệ mới (SMR) & Hydro Xanh",
            Description = "Lò phản ứng hạt nhân mô-đun nhỏ SMR cấp điện nền 24/7 cho cụm AI/công nghiệp nặng và chuỗi sản xuất điện phân hydro/amoniac xanh.",
            CapitalIntensity = "Rất cao",
            PolicySensitivity = 92,
            AutomationRiskPct = 14,
            MaturityStage = "Emerging",
            AvgMarginPct = 35,
            EntryBarrier = "Cao"
        },
        new()
        {
            Code = "CIRCULAR_WATER_ENV",
            SectorCode = "AGRICULTURE",
            Name = "Kinh tế Tuần hoàn, An ninh Nước sạch & Xử lý Môi trường",
            Description = "Hệ thống lọc nước siêu tinh khiết cho fab bán dẫn & Data Center, chống xâm nhập mặn ĐBSCL, tái chế tuần hoàn nước thải và xử lý rác thải công nghiệp.",
            CapitalIntensity = "Cao",
            PolicySensitivity = 80,
            AutomationRiskPct = 18,
            MaturityStage = "Emerging",
            AvgMarginPct = 27,
            EntryBarrier = "Trung bình"
        }
    };

    private static async Task EnsureTransportAnnualMetricsAsync(
        AppDbContext db,
        Dictionary<string, GeoNode> nodeMap,
        CancellationToken ct)
    {
        var anchorGeos = nodeMap.Values
            .Where(n => n.Code.Equals("WORLD", StringComparison.OrdinalIgnoreCase) ||
                        n.Level == 0 ||
                        n.Level == 1 ||
                        CoreVnProvinceCodes.Contains(n.Code, StringComparer.OrdinalIgnoreCase))
            .Select(n => n.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var existingTransportKeys = (await db.SectorAnnualMetrics.AsNoTracking()
            .Where(x => x.SectorCode == "TRANSPORT")
            .Select(x => new { x.GeoCode, x.Year })
            .ToListAsync(ct))
            .Select(x => $"{x.GeoCode}|{x.Year}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var sliceTotalMap = (await db.SectorAnnualMetrics.AsNoTracking()
            .Where(x => x.SectorCode != "TRANSPORT")
            .GroupBy(x => new { x.GeoCode, x.Year })
            .Select(g => new { g.Key.GeoCode, g.Key.Year, TotalGdp = g.Sum(m => m.GdpBillionUsd) })
            .ToListAsync(ct))
            .ToDictionary(x => $"{x.GeoCode}|{x.Year}", x => x.TotalGdp, StringComparer.OrdinalIgnoreCase);

        // Quét toàn bộ lát cắt (GeoCode, Year) hiện có ở tất cả các cấp (bao gồm REG-* Level 0, 2027..2035, 2022..2025, 14 tỉnh VN)
        // đang có SERVICES nhưng chưa có TRANSPORT để tách tỷ trọng GDP sang TRANSPORT đúng 1 lần (tránh double-counting).
        var serviceRows = await db.SectorAnnualMetrics
            .Where(x => x.SectorCode == "SERVICES")
            .ToListAsync(ct);

        var toInsert = new List<SectorAnnualMetric>();
        bool hasServiceUpdates = false;

        foreach (var svc in serviceRows)
        {
            if (nodeMap.TryGetValue(svc.GeoCode, out var node) &&
                !(node.Code.Equals("WORLD", StringComparison.OrdinalIgnoreCase) || node.Level >= 0))
            {
                continue;
            }

            var key = $"{svc.GeoCode}|{svc.Year}";
            if (existingTransportKeys.Contains(key)) continue;

            double sharePct = ResolveTransportSharePct(svc.GeoCode);
            double sliceTotal = sliceTotalMap.TryGetValue(key, out var st) && st > 0.05
                ? st
                : svc.GdpBillionUsd * 3.0;
            double rawTransportGdp = Math.Round(Math.Max(0.01, sliceTotal * (sharePct / 100.0)), 2);
            double carvedGdp = Math.Min(rawTransportGdp, Math.Round(svc.GdpBillionUsd * 0.45, 2));

            if (carvedGdp > 0.01 && svc.GdpBillionUsd > carvedGdp)
            {
                svc.GdpBillionUsd = Math.Round(svc.GdpBillionUsd - carvedGdp, 2);
                hasServiceUpdates = true;
            }
            else if (carvedGdp <= 0)
            {
                carvedGdp = Math.Round(Math.Max(0.01, rawTransportGdp), 2);
            }

            toInsert.Add(BuildTransportMetric(svc.GeoCode, svc.Year, sharePct, carvedGdp, svc.GrowthRatePct));
            existingTransportKeys.Add(key);
        }

        if (hasServiceUpdates)
        {
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }
        else if (db.ChangeTracker.Entries().Any())
        {
            db.ChangeTracker.Clear();
        }

        if (anchorGeos.Count > 0)
        {
            // Bổ sung các năm mốc còn thiếu nếu một địa bàn chưa từng có dữ liệu SERVICES ở mốc đó
            var gdp2026ByGeo = await db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.Year == 2026 && x.SectorCode != "TRANSPORT" && anchorGeos.Contains(x.GeoCode))
                .GroupBy(x => x.GeoCode)
                .Select(g => new { GeoCode = g.Key, TotalGdp = g.Sum(m => m.GdpBillionUsd) })
                .ToDictionaryAsync(x => x.GeoCode, x => x.TotalGdp, StringComparer.OrdinalIgnoreCase, ct);

            var growth2026ByGeo = await db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.Year == 2026 && x.SectorCode == "SERVICES" && anchorGeos.Contains(x.GeoCode))
                .GroupBy(x => x.GeoCode)
                .Select(g => new { GeoCode = g.Key, AvgGrowth = g.Average(m => m.GrowthRatePct) })
                .ToDictionaryAsync(x => x.GeoCode, x => x.AvgGrowth, StringComparer.OrdinalIgnoreCase, ct);

            foreach (var geoCode in anchorGeos)
            {
                double sharePct = ResolveTransportSharePct(geoCode);
                double base2026Gdp = gdp2026ByGeo.TryGetValue(geoCode, out var sumGdp) && sumGdp > 0.5
                    ? sumGdp
                    : EstimateFallbackTotalGdp2026(geoCode);
                double baseGrowth = growth2026ByGeo.TryGetValue(geoCode, out var svcG) ? svcG : 4.2;

                foreach (var yr in TransportMetricYears)
                {
                    var key = $"{geoCode}|{yr}";
                    if (existingTransportKeys.Contains(key)) continue;

                    double eraMult = ResolveTransportEraMult(yr);
                    double gdp = Math.Round(Math.Max(0.05, base2026Gdp * eraMult * (sharePct / 100.0)), 2);

                    toInsert.Add(BuildTransportMetric(geoCode, yr, sharePct, gdp, baseGrowth));
                    existingTransportKeys.Add(key);
                }
            }
        }

        if (toInsert.Count > 0)
        {
            await BatchInsertAsync(db, toInsert, 800, ct);
        }
    }

    private static double ResolveTransportEraMult(int yr) => yr switch
    {
        <= -2000 => 0.03,
        <= 1000 => 0.06,
        <= 1760 => 0.10,
        <= 1950 => 0.16,
        <= 1986 => 0.24,
        <= 2000 => 0.44,
        <= 2010 => 0.65,
        <= 2015 => 0.78,
        <= 2020 => 0.86,
        <= 2024 => 0.95,
        <= 2026 => 1.00,
        <= 2031 => Math.Round(1.00 + (yr - 2026) * 0.048, 3),
        _ => Math.Round(1.24 + (yr - 2031) * 0.06, 3)
    };

    private static SectorAnnualMetric BuildTransportMetric(
        string geoCode,
        int yr,
        double sharePct,
        double gdp,
        double baseGrowth)
    {
        bool isForecast = yr >= 2027;
        double eraMult = ResolveTransportEraMult(yr);
        double yearGrowth = yr == 2020
            ? -3.2
            : Math.Round(Math.Clamp(baseGrowth + (sharePct >= 8.0 ? 2.4 : 1.6) + (isForecast ? 0.9 : 0), -4.0, 16.0), 2);
        double indexVal = yr < 1950
            ? Math.Round(Math.Clamp(30 + eraMult * 400 + sharePct * 3.0, 15, 350), 1)
            : Math.Round(Math.Clamp(320 + eraMult * 260 + sharePct * 14.5 + yearGrowth * 6.0, 45, 985), 1);
        double empShare = Math.Round(Math.Clamp(sharePct * 0.95, 2.5, 14.0), 1);
        double svcImpact = Math.Round(Math.Clamp(indexVal / 9.2 + yearGrowth * 1.5, 15, 97), 1);
        double spread = isForecast ? (yr - 2026) * 0.025 * indexVal : 0;

        return new SectorAnnualMetric
        {
            GeoCode = geoCode,
            SectorCode = "TRANSPORT",
            Year = yr,
            IndexValue = indexVal,
            GdpBillionUsd = gdp,
            GrowthRatePct = yearGrowth,
            EmploymentSharePct = empShare,
            ServiceImpactScore = svcImpact,
            IsForecast = isForecast,
            ConfidenceLow = Math.Round(Math.Max(5, indexVal - spread), 1),
            ConfidenceHigh = Math.Round(Math.Min(1000, indexVal + spread), 1),
            SourceNote = isForecast
                ? "Dự báo Vận tải & Logistics UNCTAD/ITF (2027–2036)"
                : "UNCTAD Maritime / ICAO Air Cargo / World Bank LPI"
        };
    }

    private static async Task EnsureNewSubIndustryMetricsAsync(
        AppDbContext db,
        Dictionary<string, GeoNode> nodeMap,
        CancellationToken ct)
    {
        var newSubs = BuildAdditionalSubIndustries();
        var newSubCodes = newSubs.Select(s => s.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var years = new[] { 2026, 2036 };

        var targetGeos = KeySubMetricCountries
            .Where(nodeMap.ContainsKey)
            .ToList();

        if (targetGeos.Count == 0) return;

        var existingRows = await db.SubIndustryMetrics
            .Where(x => targetGeos.Contains(x.GeoCode) && years.Contains(x.Year))
            .ToListAsync(ct);

        var existingKeys = existingRows
            .Select(x => $"{x.GeoCode}|{x.SubIndustryCode}|{x.Year}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toInsert = new List<SubIndustryMetric>();

        foreach (var geo in targetGeos)
        {
            foreach (var yr in years)
            {
                foreach (var sub in newSubs)
                {
                    var key = $"{geo}|{sub.Code}|{yr}";
                    if (existingKeys.Contains(key)) continue;

                    bool boosted = IsBoostedForCountry(geo, sub.Code);
                    double rawShare = ComputeSubShareBase(geo, sub, yr, boosted);
                    double growth = Math.Round(
                        (sub.MaturityStage == "Emerging" ? 13.8 : sub.MaturityStage == "Growing" ? 9.6 : 5.1)
                        + (boosted ? 3.2 : 0.0)
                        + (yr >= 2036 ? 1.1 : 0.0), 2);
                    double score = Math.Round(Math.Clamp(
                        (boosted ? 85.0 : sub.MaturityStage == "Emerging" ? 77.0 : sub.MaturityStage == "Growing" ? 70.0 : 58.0)
                        + growth * 0.35, 35, 97), 1);
                    double globalScore = Math.Round(Math.Clamp(score + 3.0, 40, 98), 1);
                    double policy = boosted ? 78.0 : 44.0;
                    string rec = score >= 74 ? "NÊN ĐẦU TƯ" : "THEO DÕI";

                    var metric = new SubIndustryMetric
                    {
                        GeoCode = geo,
                        SubIndustryCode = sub.Code,
                        Year = yr,
                        GrowthRatePct = growth,
                        SharePct = rawShare,
                        InvestmentScore = score,
                        GlobalTrajectoryScore = globalScore,
                        PolicySupportScore = policy,
                        LocalMaturityNote = boosted
                            ? $"Động lực trọng tâm v5.1 tại {geo} giai đoạn {yr}."
                            : $"Phát triển ổn định theo chu kỳ kinh tế {geo} năm {yr}.",
                        CrowdingOutRisk = boosted ? "Thấp" : "Trung bình",
                        Recommendation = rec,
                        Rationale = $"Chỉ số hoàn thiện 45 phân ngành ({sub.Name}) tại {geo} năm {yr}, biên lợi nhuận gộp ~{sub.AvgMarginPct:0.#}%."
                    };

                    toInsert.Add(metric);
                    existingRows.Add(metric);
                    existingKeys.Add(key);
                }
            }
        }

        if (toInsert.Count > 0)
        {
            db.SubIndustryMetrics.AddRange(toInsert);
            await db.SaveChangesAsync(ct);
        }

        // Cân bằng lại SharePct cho các (GeoCode, Year) có tổng lệch khỏi 100% (trường hợp DB Neon cũ nâng cấp từ 28 lên 45 phân ngành)
        bool normalizedAny = false;
        var grouped = existingRows.GroupBy(x => new { x.GeoCode, x.Year });
        foreach (var grp in grouped)
        {
            var rows = grp.ToList();
            if (rows.Count < 35) continue;
            double total = rows.Sum(r => r.SharePct);
            if (total > 0 && (total < 98.5 || total > 101.5))
            {
                foreach (var r in rows)
                {
                    r.SharePct = Math.Round((Math.Max(0.15, r.SharePct) / total) * 100.0, 2);
                }
                normalizedAny = true;
            }
        }

        if (normalizedAny)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureTransportCorridorsAsync(
        AppDbContext db,
        Dictionary<string, GeoNode> nodeMap,
        CancellationToken ct)
    {
        var existingKeys = (await db.SectorFlowEdges.AsNoTracking()
            .Where(x => x.SectorCode == "TRANSPORT")
            .Select(x => new { x.Year, x.SectorCode, x.SourceGeoCode, x.TargetGeoCode })
            .ToListAsync(ct))
            .Select(x => $"{x.Year}|{x.SectorCode}|{x.SourceGeoCode}|{x.TargetGeoCode}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var corridors = BuildTransportCorridors();
        var toAdd = new List<SectorFlowEdge>();

        foreach (var yr in CorridorYears)
        {
            double yrMult = yr switch
            {
                2010 => 0.48,
                2020 => 0.76,
                2026 => 1.00,
                2031 => 1.26,
                _ => 1.56
            };

            foreach (var c in corridors)
            {
                if (!nodeMap.TryGetValue(c.Src, out var src) || !nodeMap.TryGetValue(c.Tgt, out var tgt))
                {
                    continue;
                }

                var key = $"{yr}|TRANSPORT|{c.Src}|{c.Tgt}";
                if (existingKeys.Contains(key)) continue;

                double vol = Math.Round(c.Vol2026UsdBn * yrMult, 2);
                double intensity = Math.Round(Math.Clamp(42 + Math.Log10(Math.Max(1.0, vol)) * 26, 30, 99), 1);
                double growth = yr >= 2027 ? Math.Round(c.GrowthPct * 1.1, 2) : c.GrowthPct;

                toAdd.Add(new SectorFlowEdge
                {
                    Year = yr,
                    SectorCode = "TRANSPORT",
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

    private static async Task EnsureCompletenessProductsAsync(AppDbContext db, CancellationToken ct)
    {
        var existingCodes = (await db.EconomicProducts.AsNoTracking()
            .Select(x => x.Code)
            .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newProducts = BuildCompletenessProducts()
            .Where(p => !existingCodes.Contains(p.Code))
            .ToList();

        if (newProducts.Count > 0)
        {
            db.EconomicProducts.AddRange(newProducts);
            await db.SaveChangesAsync(ct);
        }
    }

    private sealed record TransportCorridorSpec(
        string Src,
        string Tgt,
        string SubCode,
        double Vol2026UsdBn,
        double GrowthPct,
        string Label,
        string Narrative);

    private static List<TransportCorridorSpec> BuildTransportCorridors() => new()
    {
        // Maritime Container & Chokepoints (11)
        new("CN", "NL", "MARITIME_SHIPPING", 148.0, 7.8,
            "Thượng Hải ➔ Malacca–Suez–Rotterdam (Container Hàng hải)",
            "Tuyến vận tải biển huyết mạch Á–Âu qua eo biển Malacca và kênh đào Suez kết nối trực tiếp siêu cảng Rotterdam Maasvlakte 2."),
        new("SG", "NL", "MARITIME_SHIPPING", 86.0, 8.4,
            "Singapore Tuas ➔ Rotterdam (Trung chuyển Container & Nhiên liệu Xanh)",
            "Hành lang cảng xanh Singapore–Rotterdam chuẩn hóa tàu chạy methanol xanh và chứng từ hải quan số."),
        new("VN-VT", "US", "MARITIME_SHIPPING", 44.0, 12.8,
            "Cảng Nước sâu Cái Mép ➔ Los Angeles / Long Beach (Tàu mẹ Trực tiếp)",
            "Tuyến tàu container mẹ >18.000 TEU đi thẳng từ Cái Mép–Thị Vải sang Bờ Tây Hoa Kỳ không cần trung chuyển qua Singapore/Hồng Kông."),
        new("VN-HP", "JP", "MARITIME_SHIPPING", 18.5, 10.6,
            "Cảng Lạch Huyện ➔ Tokyo / Yokohama (Container Công nghiệp)",
            "Kết nối trực tiếp linh kiện ô tô, điện tử và cơ khí chính xác từ vùng kinh tế Bắc Bộ tới các cảng Nhật Bản."),
        new("VN-HP", "KR", "MARITIME_SHIPPING", 22.0, 11.2,
            "Lạch Huyện ➔ Busan (Feeder & Chuỗi cung ứng Samsung/LG)",
            "Tuyến vận tải biển tốc độ cao phục vụ chuỗi vật tư màn hình OLED, pin và đóng gói bán dẫn Hàn–Việt."),
        new("KR", "US", "MARITIME_SHIPPING", 94.0, 8.2,
            "Cảng Busan ➔ Long Beach (Container Xuyên Thái Bình Dương)",
            "Hành lang vận tải biển chủ lực chở ô tô điện, pin, bán dẫn và thiết bị nặng từ Hàn Quốc sang Hoa Kỳ."),
        new("JP", "US", "MARITIME_SHIPPING", 88.0, 6.4,
            "Yokohama / Narita ➔ Bờ Tây Hoa Kỳ (Hàng hải & Air-Sea)",
            "Vận chuyển máy công cụ CNC, robot công nghiệp, ô tô và linh kiện bán dẫn Nhật–Mỹ."),
        new("CN", "US", "MARITIME_SHIPPING", 215.0, 5.2,
            "Ningbo / Thượng Hải ➔ Los Angeles / Long Beach (Siêu tuyến Thái Bình Dương)",
            "Tuyến container thương mại lớn nhất thế giới chịu tác động trực tiếp từ chu kỳ tồn kho, thuế quan và cước SCFI."),
        new("AE", "DE", "AVIATION_AIRCARGO", 42.0, 11.4,
            "Jebel Ali Dubai ➔ Hamburg / Frankfurt (Sea–Air Hub)",
            "Mô hình vận tải kết hợp Biển–Hàng không rút ngắn 50% thời gian giao hàng từ châu Á sang châu Âu khi Biển Đỏ biến động."),
        new("BR", "CN", "MARITIME_SHIPPING", 78.0, 7.6,
            "Cảng Santos / Tubarão ➔ Thanh Đảo (Tàu hàng rời Dry Bulk)",
            "Tuyến tàu Capesize & Panamax vận chuyển đậu tương, quặng sắt và đường từ Brazil sang Trung Quốc."),
        new("AU", "CN", "MARITIME_SHIPPING", 84.0, 6.8,
            "Port Hedland ➔ Thượng Hải (Capesize Bulk Quặng sắt & Lithium)",
            "Hành lang tàu hàng rời lớn nhất hành tinh cung ứng quặng sắt, lithium spodumene và LNG cho công nghiệp châu Á."),

        // Aviation & Air Cargo (5)
        new("US", "DE", "AVIATION_AIRCARGO", 62.0, 9.2,
            "Memphis / Anchorage ➔ Frankfurt (Air Cargo Chuyên dụng)",
            "Mạng lưới máy bay chở hàng thân rộng FedEx/UPS/Lufthansa Cargo vận chuyển dược phẩm sinh học, chip và linh kiện hàng không."),
        new("TW", "US", "AVIATION_AIRCARGO", 74.0, 16.4,
            "Sân bay Đào Viên ➔ San Jose / Austin (Air Cargo Chip AI)",
            "Tuyến bay freighter ưu tiên chở wafer TSMC, GPU NVIDIA B200 và máy chủ AI tới các trung tâm dữ liệu Hoa Kỳ."),
        new("US", "VN-HCM", "AVIATION_AIRCARGO", 14.2, 15.8,
            "Hoa Kỳ ➔ Tân Sơn Nhất / Long Thành (Air Cargo Bán dẫn & CNC)",
            "Vận chuyển thiết bị bán dẫn Intel/Apple, linh kiện hàng không và dược phẩm giá trị cao vào cửa ngõ Long Thành–TP.HCM."),
        new("AE", "VN-HN", "AVIATION_AIRCARGO", 8.4, 14.2,
            "Dubai DWC ➔ Nội Bài (Emirates / Etihad Air Cargo)",
            "Cầu nối vận tải hàng không 24/7 cho điện tử Bắc Ninh–Thái Nguyên và hàng lạnh xuất khẩu sang Trung Đông–EU."),
        new("SG", "AU", "AVIATION_AIRCARGO", 29.0, 10.4,
            "Changi ➔ Sydney (Air Cargo Dược phẩm & Hàng hải)",
            "Hành lang vận tải tốc độ cao kết nối trung tâm trung chuyển Singapore với Sydney và Western Sydney Aerotropolis."),

        // Rail Freight & Cross-Border Multimodal (9)
        new("CN", "PL", "RAIL_FREIGHT", 54.0, 9.5,
            "Trung Quốc ➔ Kazakhstan ➔ Ba Lan (Đường sắt Liên vận Á–Âu)",
            "Tuyến China–Europe Railway Express qua cửa khẩu Małaszewicze rút ngắn thời gian Á–Âu còn 14–18 ngày so với 40 ngày đường biển."),
        new("RU", "CN", "RAIL_FREIGHT", 66.0, 11.8,
            "Đường sắt Xuyên Siberia & Vladivostok ➔ Đông Bắc Trung Quốc",
            "Trục vận tải đường sắt năng lượng, ngũ cốc, gỗ và container trung chuyển Á–Âu kết nối trực tiếp vùng Đông Bắc Trung Quốc."),
        new("RU", "IN", "RAIL_FREIGHT", 34.0, 14.6,
            "Hành lang Vận tải Bắc–Nam INSTC (Biển Caspi ➔ Ấn Độ)",
            "Tuyến đa phương thức đường sắt–biển qua Caspi kết nối Nga, Trung Á và cảng Ấn Độ né hoàn toàn kênh đào Suez."),
        new("CN", "VN-HN", "RAIL_FREIGHT", 31.0, 14.8,
            "Côn Minh / Nam Ninh ➔ Lào Cai–Hà Nội–Hải Phòng & Đồng Đăng (Đường sắt 1.435mm)",
            "Nâng cấp liên vận khổ tiêu chuẩn 1.435mm kết nối chuỗi linh kiện điện tử, máy móc và nông sản xuất khẩu trực tiếp vào Trung Quốc."),
        new("CN", "TH", "RAIL_FREIGHT", 26.0, 13.2,
            "Đường sắt Cao tốc Côn Minh–Viêng Chăn–Bangkok",
            "Tuyến đường sắt liên vận Đông Nam Á giúp nông sản chuỗi lạnh Thái Lan và hàng công nghiệp kết nối thẳng nội địa Trung Quốc."),
        new("MX", "US", "ROAD_LASTMILE_EV", 165.0, 10.8,
            "Monterrey ➔ Laredo Texas (Hành lang Đường bộ & Đường sắt USMCA)",
            "Cửa khẩu thương mại bộ–sắt bận rộn nhất Bắc Mỹ vận chuyển ô tô, máy chủ AI và linh kiện nearshoring."),
        new("DE", "NL", "PORT_ICD_3PL", 76.0, 7.1,
            "Sông Rhine & Đường sắt Ruhr ➔ Cảng Rotterdam (Đa phương thức 4PL)",
            "Trục sà lan sông Rhine và đường sắt điện khí hóa nối khu công nghiệp Ruhr Đức với cảng container tự động Rotterdam."),
        new("VN-HN", "VN-HCM", "RAIL_FREIGHT", 64.0, 12.6,
            "Trục Đa phương thức Bắc–Nam (Đường sắt–Bộ–Hàng không)",
            "Xương sống vận tải quốc gia chuẩn bị bước nhảy vọt từ tuyến đường sắt tốc độ cao Bắc–Nam và cao tốc hoàn chỉnh."),
        new("VN-HCM", "VN-VT", "PORT_ICD_3PL", 29.0, 14.4,
            "TP.HCM / Bình Dương ➔ Cảng Cái Mép (Sà lan & Cao tốc Container)",
            "Luồng sà lan thủy nội địa và cao tốc Biên Hòa–Vũng Tàu gom hàng KCN Đông Nam Bộ ra tàu mẹ Cái Mép.")
    };

    private static List<EconomicProduct> BuildCompletenessProducts() => new()
    {
        // 5 sản phẩm TRANSPORT
        new()
        {
            Code = "TRN-GREEN-METHANOL-VESSEL",
            NameVi = "Tàu Container Chạy Methanol Xanh (Dual-Fuel)",
            NameEn = "Dual-Fuel Green Methanol Container Vessels",
            HsCode = "8901.90",
            SectorCode = "TRANSPORT",
            SubIndustryCode = "MARITIME_SHIPPING",
            EraTag = "Tương lai 2036",
            PrimaryRegions = "SG,NL,KR,CN,VN,VN-VT,VN-HP,DE,WORLD",
            ExportHub = "Hàn Quốc (HD Hyundai), Trung Quốc, Nhật Bản",
            ImportHub = "Maersk, CMA CGM, Cảng Singapore, Rotterdam, Cái Mép",
            MarketSizeUsdBn = 112.0,
            GrossMarginPct = 26.5,
            Cagr2026To2036Pct = 24.6,
            ReplacesProduct = "Tàu container chạy dầu nặng HFO phát thải lưu huỳnh và CO2 cao",
            NextGenReplacement = "Tàu chở hàng chạy Amoniac xanh & Động cơ hạt nhân thương mại",
            ValueChainSummary = "Đóng tàu dual-fuel -> Nhiên liệu methanol sinh học/điện phân -> Cấp bunkering tại cảng xanh -> Vận tải biển Net-Zero.",
            ActionableOpportunityVi = "Đầu tư dịch vụ tiếp nhiên liệu methanol xanh tại Cái Mép/Lạch Huyện và đóng mới sà lan vận tải ven biển chuẩn FuelEU Maritime.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://unctad.org/topic/transport-and-trade-logistics",
            SummaryVi = "Chuẩn đội tàu bắt buộc giai đoạn 2026–2036 dưới áp lực thuế carbon hàng hải IMO và EU ETS."
        },
        new()
        {
            Code = "TRN-SEMI-AIR-CARGO",
            NameVi = "Dịch vụ Air Cargo Bán dẫn & Dược phẩm Chuỗi lạnh",
            NameEn = "Dedicated Semiconductor & Pharma Air Freight",
            HsCode = "SVC-5120",
            SectorCode = "TRANSPORT",
            SubIndustryCode = "AVIATION_AIRCARGO",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "US,TW,SG,AE,DE,KR,VN,VN-HCM,VN-HN,VN-DNA,WORLD",
            ExportHub = "Đài Loan, Mỹ, Hàn Quốc, UAE, Singapore",
            ImportHub = "Cụm Fab bán dẫn & Data Center toàn cầu (US, EU, VN, SG)",
            MarketSizeUsdBn = 138.0,
            GrossMarginPct = 23.0,
            Cagr2026To2036Pct = 14.8,
            ReplacesProduct = "Chuyển hàng lẫn trong khoang hành khách thiếu kiểm soát rung/nhiệt",
            NextGenReplacement = "Đội bay Freighter thế hệ mới A350F/777-8F tích hợp IoT tự động",
            ValueChainSummary = "Phòng sạch nhà máy chip -> Xe tải giảm chấn -> Kho lạnh CEIV sân bay -> Máy bay freighter chuyên dụng.",
            ActionableOpportunityVi = "Phát triển kho lạnh hàng không đạt chuẩn IATA CEIV Pharma/Chip quanh Sân bay Long Thành và Nội Bài.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.iata.org/en/programs/cargo/",
            SummaryVi = "Tuyến vận tải hàng không biên lợi nhuận cao nhất nhờ làn sóng máy chủ AI, chip và thuốc sinh học."
        },
        new()
        {
            Code = "TRN-EURASIA-RAIL",
            NameVi = "Dịch vụ Đường sắt Liên vận Xuyên lục địa (1.435mm)",
            NameEn = "Standard-Gauge Intermodal Freight Rail Service",
            HsCode = "SVC-4910",
            SectorCode = "TRANSPORT",
            SubIndustryCode = "RAIL_FREIGHT",
            EraTag = "Tương lai 2036",
            PrimaryRegions = "CN,PL,DE,RU,KZ,VN,VN-HN,VN-HP,TH,IN,WORLD",
            ExportHub = "Trung Quốc, Ba Lan, Đức, Việt Nam (Lào Cai–Hà Nội–Hải Phòng)",
            ImportHub = "Liên minh Châu Âu, Nga, Ấn Độ, ASEAN",
            MarketSizeUsdBn = 164.0,
            GrossMarginPct = 21.5,
            Cagr2026To2036Pct = 13.4,
            ReplacesProduct = "Vận tải xe tải đường dài phát thải cao & đường biển chậm khi tắc Suez",
            NextGenReplacement = "Đường sắt cao tốc chở hàng 250 km/h & Hệ thống chuyển khổ ray tự động",
            ValueChainSummary = "Cảng cạn ICD gom hàng -> Đầu máy điện hóa -> Thông quan biên giới số -> Phân phối chặng cuối.",
            ActionableOpportunityVi = "Đầu tư bãi container ngoại quan và kho trung chuyển đa phương thức tại ga Yên Viên, Lào Cai và Hải Phòng.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.worldbank.org/en/topic/transport",
            SummaryVi = "Giải pháp giảm 70% phát thải so với đường bộ và nhanh gấp đôi đường biển trên các trục lục địa."
        },
        new()
        {
            Code = "TRN-AUTO-DEEPSEA-PORT",
            NameVi = "Hệ thống Cảng Container Nước sâu Tự động hóa & ICD 4PL",
            NameEn = "Automated Deep-Sea Container Terminal & Digital 4PL",
            HsCode = "SVC-5222",
            SectorCode = "TRANSPORT",
            SubIndustryCode = "PORT_ICD_3PL",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "SG,NL,CN,US,KR,AE,VN,VN-VT,VN-HP,DE,WORLD",
            ExportHub = "Singapore Tuas, Rotterdam Maasvlakte 2, Thượng Hải Dương Sơn, Cái Mép",
            ImportHub = "Các hãng tàu liên minh toàn cầu & Doanh nghiệp xuất nhập khẩu",
            MarketSizeUsdBn = 210.0,
            GrossMarginPct = 32.0,
            Cagr2026To2036Pct = 11.9,
            ReplacesProduct = "Cảng sông mớn nước nông bốc xếp thủ công ùn tắc",
            NextGenReplacement = "Cảng thông minh Digital Twin với cẩu tự hành 5G và xe AGV không người lái",
            ValueChainSummary = "Cầu bến nước sâu >16m -> Cẩu STS tự động -> Xe tự hành AGV -> Hải quan một cửa số & Sà lan ICD.",
            ActionableOpportunityVi = "Đầu tư phần mềm điều phối cảng TOS, dịch vụ sà lan xanh và kho ngoại quan thông minh nối Cái Mép – TP.HCM.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://lpi.worldbank.org/",
            SummaryVi = "Hạ tầng xương sống giúp giảm 20–30% chi phí logistics quốc gia và đón tàu mẹ siêu trọng tải."
        },
        new()
        {
            Code = "TRN-EV-LASTMILE-3PL",
            NameVi = "Đội xe Tải Điện & Kho Fulfillment Robot Chặng cuối",
            NameEn = "Commercial EV Freight Fleets & Robotic Last-Mile 3PL",
            HsCode = "8704.60",
            SectorCode = "TRANSPORT",
            SubIndustryCode = "ROAD_LASTMILE_EV",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "US,CN,DE,MX,VN,VN-HCM,VN-HN,VN-BD,TH,ID,WORLD",
            ExportHub = "Trung Quốc, Mỹ, Đức, Việt Nam",
            ImportHub = "Sàn TMĐT, Chuỗi bán lẻ hiện đại & KCN xuất khẩu",
            MarketSizeUsdBn = 185.0,
            GrossMarginPct = 19.8,
            Cagr2026To2036Pct = 19.2,
            ReplacesProduct = "Xe tải diesel cũ và đội giao nhận thủ công rời rạc",
            NextGenReplacement = "Xe tải tự hành cấp độ 4 kết hợp drone giao hàng đô thị",
            ValueChainSummary = "Kho phân loại tự động AGV -> Trạm sạc nhanh Depot -> Xe tải van điện -> Giao nhận 2 giờ.",
            ActionableOpportunityVi = "Chuyển đổi đội xe giao nhận TMĐT sang xe tải điện và cung cấp phần mềm tối ưu tuyến đường bằng AI.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.itf-oecd.org/",
            SummaryVi = "Điện hóa vận tải đường bộ chặng cuối giúp cắt 35% chi phí nhiên liệu và đạt chuẩn Scope 3 cho nhãn hàng."
        },

        // 9 sản phẩm bổ sung cho các ngành còn thiếu
        new()
        {
            Code = "IND-RARE-EARTH-LITHIUM",
            NameVi = "Đất hiếm Tinh luyện (NdPr) & Lithium Cấp độ Pin",
            NameEn = "Refined Rare Earths (NdPr) & Battery-Grade Lithium",
            HsCode = "2836.91",
            SectorCode = "INDUSTRY",
            SubIndustryCode = "CRITICAL_MINERALS",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "CN,AU,CL,AR,ID,VN,US,DE,WORLD",
            ExportHub = "Trung Quốc, Úc, Chile, Indonesia",
            ImportHub = "Nhà máy pin EV, Tua-bin gió, Động cơ robot & Quốc phòng Mỹ/EU/Nhật",
            MarketSizeUsdBn = 132.0,
            GrossMarginPct = 36.5,
            Cagr2026To2036Pct = 17.8,
            ReplacesProduct = "Xuất khẩu quặng thô chưa tách chiết & Nam châm ferrite hiệu suất thấp",
            NextGenReplacement = "Tái chế vòng kín nam châm/pin đạt chuẩn Critical Raw Materials Act",
            ValueChainSummary = "Khai thác mỏ -> Thủy luyện tinh sạch 99.5% -> Nam châm vĩnh cửu NdFeB / Tiền chất catot pin.",
            ActionableOpportunityVi = "Phát triển công nghệ tách chiết đất hiếm sạch, tái chế pin thải và chuỗi cung ứng nam châm động cơ xe điện.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.iea.org/topics/critical-minerals",
            SummaryVi = "Nút thắt địa chính trị số 1 của chuyển đổi xanh, robot hình người và công nghiệp quốc phòng."
        },
        new()
        {
            Code = "IND-AI-GRID-COPPER",
            NameVi = "Đồng Điện phân Siêu tinh khiết cho Lưới điện & Data Center AI",
            NameEn = "Electrolytic Copper for AI Data Centers & Power Grids",
            HsCode = "7403.11",
            SectorCode = "INDUSTRY",
            SubIndustryCode = "CRITICAL_MINERALS",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "CL,CN,US,DE,JP,KR,VN,ID,WORLD",
            ExportHub = "Chile, Peru, Indonesia, Trung Quốc (tinh luyện)",
            ImportHub = "Cụm Data Center AI, Nhà máy biến áp cao thế & Xe điện toàn cầu",
            MarketSizeUsdBn = 245.0,
            GrossMarginPct = 28.0,
            Cagr2026To2036Pct = 9.4,
            ReplacesProduct = "Cáp dẫn truyền thông thường mật độ dòng thấp",
            NextGenReplacement = "Vật liệu siêu dẫn nhiệt độ cao & Kết nối quang học CPO trong rack AI",
            ValueChainSummary = "Quặng đồng -> Luyện tinh đồng catot 99.99% -> Thanh cái (Busbar), cáp ngầm cao thế & cuộn dây biến áp.",
            ActionableOpportunityVi = "Sản xuất cáp điện cao thế, thanh cái đồng mạ bạc cho tủ rack AI và mở rộng năng lực tái chế đồng công nghiệp.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.worldbank.org/en/research/commodity-markets",
            SummaryVi = "Mỗi cụm Data Center AI và đường dây điện gió ngoài khơi tiêu thụ lượng đồng gấp 4–6 lần hạ tầng cũ."
        },
        new()
        {
            Code = "SCI-LEO-UAV-CONSTELLATION",
            NameVi = "Chòm sao Vệ tinh LEO & Hệ thống UAV Tự hành Công nghiệp",
            NameEn = "LEO Satellite Constellations & Autonomous Industrial UAVs",
            HsCode = "8806.29",
            SectorCode = "SCIENCE",
            SubIndustryCode = "AEROSPACE_DEFENSE",
            EraTag = "Tương lai 2036",
            PrimaryRegions = "US,DE,FR,GB,JP,CN,IL,VN,WORLD",
            ExportHub = "Hoa Kỳ, Liên minh Châu Âu, Israel, Nhật Bản",
            ImportHub = "Viễn thông hàng hải, Nông nghiệp chính xác, An ninh hạ tầng & Giao nhận",
            MarketSizeUsdBn = 128.0,
            GrossMarginPct = 35.0,
            Cagr2026To2036Pct = 23.6,
            ReplacesProduct = "Vệ tinh GEO đắt đỏ & Kiểm tra đường dây/công trình thủ công",
            NextGenReplacement = "Mạng vệ tinh Direct-to-Device 6G & Bầy đàn drone AI tự trị",
            ValueChainSummary = "Vật liệu composite siêu nhẹ -> Cảm biến LiDAR/Radar -> Tên lửa phóng tái sử dụng -> Dịch vụ dữ liệu không gian.",
            ActionableOpportunityVi = "Gia công linh kiện cơ khí hàng không chính xác, phần mềm phân tích ảnh vệ tinh và dịch vụ drone kiểm tra điện gió.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.oecd.org/en/topics/space-economy.html",
            SummaryVi = "Kinh tế tầm thấp và quỹ đạo thấp mở ra lớp dịch vụ kết nối và giám sát trái đất theo thời gian thực."
        },
        new()
        {
            Code = "SCI-SUBSEA-FIBER-6G",
            NameVi = "Cáp quang Biển Liên lục địa & Hạ tầng Mạng 5G/6G",
            NameEn = "Subsea Fiber-Optic Cables & 5G/6G Core Backbone",
            HsCode = "8544.70",
            SectorCode = "SCIENCE",
            SubIndustryCode = "TELECOM_SUBSEA",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "SG,US,JP,FR,VN,VN-DN,VN-HCM,VN-VT,WORLD",
            ExportHub = "Pháp (Alcatel), Nhật Bản (NEC), Mỹ (SubCom), Trung Quốc",
            ImportHub = "Trung tâm dữ liệu Hyperscale, Nhà mạng viễn thông & Chính phủ",
            MarketSizeUsdBn = 74.0,
            GrossMarginPct = 33.5,
            Cagr2026To2036Pct = 15.2,
            ReplacesProduct = "Tuyến cáp quang dung lượng thấp cũ dễ đứt gãy đơn tuyến",
            NextGenReplacement = "Cáp quang đa lõi (SDM) tích hợp cảm biến đáy biển & Chuyển mạch quang 6G",
            ValueChainSummary = "Sợi quang siêu sạch -> Bọc thép chống áp lực biển -> Tàu rải cáp chuyên dụng -> Trạm cập bờ CLS & Data Center.",
            ActionableOpportunityVi = "Đầu tư trạm cập bờ cáp quang biển trung lập (Carrier-neutral CLS) tại Đà Nẵng, Vũng Tàu và Quy Nhơn.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.itu.int/",
            SummaryVi = "99% lưu lượng dữ liệu AI và tài chính xuyên lục địa chạy qua hệ thống cáp quang ngầm dưới đáy đại dương."
        },
        new()
        {
            Code = "ENG-SMR-MODULAR-REACTOR",
            NameVi = "Lò phản ứng Hạt nhân Mô-đun Nhỏ (SMR) Cấp điện AI",
            NameEn = "Small Modular Nuclear Reactors (SMR) for Baseload AI Power",
            HsCode = "8401.10",
            SectorCode = "ENERGY",
            SubIndustryCode = "NUCLEAR_HYDROGEN",
            EraTag = "Tương lai 2036",
            PrimaryRegions = "US,RU,FR,GB,KR,CN,CA,PL,SG,WORLD",
            ExportHub = "Hoa Kỳ, Nga, Pháp, Hàn Quốc, Anh",
            ImportHub = "Cụm Data Center Hyperscale, Nhà máy luyện thép xanh & Hydro",
            MarketSizeUsdBn = 156.0,
            GrossMarginPct = 35.0,
            Cagr2026To2036Pct = 24.2,
            ReplacesProduct = "Nhiệt điện than & Khí đốt phát thải cao không ổn định",
            NextGenReplacement = "Lò phản ứng thế hệ IV muối nóng chảy & Năng lượng nhiệt hạch",
            ValueChainSummary = "Nhiên liệu HALEU -> Chế tạo mô-đun tại nhà máy -> Lắp đặt tại chỗ -> Điện nền sạch 24/7 >95% công suất.",
            ActionableOpportunityVi = "Tham gia chuỗi van công nghiệp chịu nhiệt áp cao, hệ thống điều khiển số an toàn và giải pháp làm mát công nghiệp.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.world-nuclear.org/",
            SummaryVi = "Giải pháp điện nền không carbon duy nhất đáp ứng phụ tải liên tục 24/7 của các siêu cụm AI gigawatt."
        },
        new()
        {
            Code = "AG-ULTRAPURE-WATER-SYS",
            NameVi = "Hệ thống Nước Siêu tinh khiết & Tuần hoàn Chống hạn mặn",
            NameEn = "Ultrapure Water Systems & Circular Desalination",
            HsCode = "8421.21",
            SectorCode = "AGRICULTURE",
            SubIndustryCode = "CIRCULAR_WATER_ENV",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "SG,IL,SA,AE,TW,US,VN,VN-CT,VN-BN,WORLD",
            ExportHub = "Singapore, Israel, Mỹ, Nhật Bản, Đức",
            ImportHub = "Xưởng Fab bán dẫn, Data Center làm mát lỏng & Vùng ĐBSCL",
            MarketSizeUsdBn = 96.0,
            GrossMarginPct = 29.5,
            Cagr2026To2036Pct = 14.4,
            ReplacesProduct = "Khai thác nước ngầm thô lãng phí & Xả thải chưa tái chế",
            NextGenReplacement = "Hệ thống màng lọc graphene thu hồi >92% nước tuần hoàn khép kín",
            ValueChainSummary = "Màng thẩm thấu ngược RO -> Khử ion EDI -> Tái tuần hoàn nước Fab/DC -> Tưới tiêu chính xác nông nghiệp.",
            ActionableOpportunityVi = "Cung cấp hệ thống lọc nước công nghiệp tuần hoàn cho KCN bán dẫn Bắc Ninh/TP.HCM và trạm xử lý mặn ĐBSCL.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.worldbank.org/en/topic/water",
            SummaryVi = "Mỗi nhà máy bán dẫn tiêu thụ hàng triệu lít nước siêu tinh khiết mỗi ngày, biến công nghệ nước thành hạ tầng chiến lược."
        },
        new()
        {
            Code = "ECO-PARAMETRIC-CLIMATE-REIT",
            NameVi = "Bảo hiểm Tham số Khí hậu & Quỹ REITs Kho vận / Data Center",
            NameEn = "Parametric Climate Insurance & Industrial/Data Center REITs",
            HsCode = "SVC-6512",
            SectorCode = "ECONOMY",
            SubIndustryCode = "INSURANCE_REITS",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "US,SG,GB,CH,DE,JP,VN,WORLD",
            ExportHub = "Hoa Kỳ, Thụy Sĩ, Anh, Singapore",
            ImportHub = "Chủ đầu tư KCN, Nông nghiệp ĐBSCL, Logistics cảng biển & Hạ tầng số",
            MarketSizeUsdBn = 340.0,
            GrossMarginPct = 31.0,
            Cagr2026To2036Pct = 12.6,
            ReplacesProduct = "Bảo hiểm bồi thường giám định chậm trễ & BĐS sở hữu kém thanh khoản",
            NextGenReplacement = "Hợp đồng bảo hiểm tự động kích hoạt theo dữ liệu vệ tinh & Tokenized REITs",
            ValueChainSummary = "Cảm biến thời tiết/vệ tinh -> Mô hình định phí AI -> Tái bảo hiểm -> Chứng chỉ quỹ REITs thanh khoản cao.",
            ActionableOpportunityVi = "Phát triển sản phẩm bảo hiểm chỉ số thời tiết cho nông sản/vận tải biển và mô hình quỹ REITs hạ tầng KCN.",
            InvestmentVerdict = "TÍCH LŨY",
            EvidenceUrl = "https://www.imf.org/",
            SummaryVi = "Công cụ tài chính hóa rủi ro thiên tai và giải phóng vốn dài hạn cho hạ tầng kho vận, trung tâm dữ liệu."
        },
        new()
        {
            Code = "ECO-SOVEREIGN-FX-BONDS",
            NameVi = "Công cụ Phòng vệ Tỷ giá FX, Trái phiếu Xanh & Thanh khoản Đa cực",
            NameEn = "FX Hedging Instruments, Green Sovereign Bonds & Multi-Currency Liquidity",
            HsCode = "SVC-6499",
            SectorCode = "ECONOMY",
            SubIndustryCode = "SOVEREIGN_MONETARY",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "US,EU,JP,CN,SG,GB,VN,IN,BR,WORLD",
            ExportHub = "New York, London, Frankfurt, Tokyo, Singapore",
            ImportHub = "Doanh nghiệp xuất nhập khẩu, Quỹ hưu trí & Kho bạc quốc gia",
            MarketSizeUsdBn = 520.0,
            GrossMarginPct = 28.0,
            Cagr2026To2036Pct = 9.8,
            ReplacesProduct = "Vay ngoại tệ trần thả nổi không phòng vệ rủi ro tỷ giá/lãi suất",
            NextGenReplacement = "Thanh toán liên ngân hàng bản tệ tức thời (mBridge / Nexus)",
            ValueChainSummary = "Lãi suất điều hành NHTW -> Đường cong lợi suất trái phiếu -> Hợp đồng hoán đổi FX Swap -> Tín dụng xanh.",
            ActionableOpportunityVi = "Nâng cao năng lực phòng vệ rủi ro tỷ giá USD/EUR/JPY cho doanh nghiệp FDI và xuất khẩu Việt Nam.",
            InvestmentVerdict = "TÍCH LŨY",
            EvidenceUrl = "https://www.bis.org/",
            SummaryVi = "Quyết định chi phí vốn toàn cầu khi Fed, ECB và BoJ chuyển sang kỷ nguyên lãi suất bình thường hóa mới."
        },
        new()
        {
            Code = "SVC-GLOBAL-GAMING-IP",
            NameVi = "Phát hành Game Toàn cầu, Kinh tế Sáng tạo & Bản quyền IP Số",
            NameEn = "Global Mobile Gaming, Digital Media & Creative IP Licensing",
            HsCode = "SVC-5821",
            SectorCode = "SERVICES",
            SubIndustryCode = "CREATIVE_GAMING_IP",
            EraTag = "Hiện đại 2026",
            PrimaryRegions = "US,JP,KR,CN,VN,VN-HN,VN-HCM,GB,SE,WORLD",
            ExportHub = "Mỹ, Nhật Bản, Hàn Quốc, Trung Quốc, Việt Nam (Top 5 tải game di động)",
            ImportHub = "Thị trường tiêu dùng giải trí số toàn cầu",
            MarketSizeUsdBn = 285.0,
            GrossMarginPct = 44.0,
            Cagr2026To2036Pct = 13.9,
            ReplacesProduct = "Gia công đồ họa/code thuê ngoài theo giờ công giá rẻ",
            NextGenReplacement = "Studio sở hữu IP đa nền tảng tích hợp quy trình sản xuất nội dung AI",
            ValueChainSummary = "Sáng tạo IP cốt lõi -> Engine 3D/AI -> Phát hành toàn cầu App Store/Steam -> Thương mại hóa vật phẩm & Phim ảnh.",
            ActionableOpportunityVi = "Chuyển dịch các studio Việt Nam từ làm thuê outsourcing sang sở hữu IP game/hoạt hình xuất khẩu thu ngoại tệ biên cao.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://unctad.org/topic/trade-analysis/creative-economy-programme",
            SummaryVi = "Ngành xuất khẩu dịch vụ số biên lợi nhuận >40% ít phụ thuộc hạ tầng vật lý, tận dụng tốt nhân lực trẻ sáng tạo."
        }
    };

    private static double ResolveTransportSharePct(string geoCode)
    {
        if (TransportGdpShareByGeo.TryGetValue(geoCode, out var s)) return s;
        if (geoCode.Equals("VN-HP", StringComparison.OrdinalIgnoreCase) ||
            geoCode.Equals("VN-VT", StringComparison.OrdinalIgnoreCase) ||
            geoCode.Equals("VN-HCM", StringComparison.OrdinalIgnoreCase))
        {
            return 9.2;
        }
        if (geoCode.StartsWith("VN-", StringComparison.OrdinalIgnoreCase)) return 7.4;
        return 6.0;
    }

    private static double EstimateFallbackTotalGdp2026(string geoCode) => geoCode.ToUpperInvariant() switch
    {
        "WORLD" => 115_000,
        "US" => 30_200,
        "CN" => 19_500,
        "DE" => 4_750,
        "JP" => 4_350,
        "IN" => 4_280,
        "GB" => 3_680,
        "FR" => 3_280,
        "BR" => 2_350,
        "RU" => 2_240,
        "VN" => 506,
        _ => geoCode.StartsWith("VN-", StringComparison.OrdinalIgnoreCase) ? 25 : 420
    };

    private static bool IsBoostedForCountry(string geo, string subCode) => (geo.ToUpperInvariant(), subCode) switch
    {
        ("SG", "MARITIME_SHIPPING" or "PORT_ICD_3PL" or "AVIATION_AIRCARGO" or "SOVEREIGN_MONETARY") => true,
        ("NL", "MARITIME_SHIPPING" or "PORT_ICD_3PL" or "GEOPOLITICAL_TRADE" or "CIRCULAR_WATER_ENV") => true,
        ("AE", "AVIATION_AIRCARGO" or "MARITIME_SHIPPING" or "PORT_ICD_3PL") => true,
        ("VN", "PORT_ICD_3PL" or "MARITIME_SHIPPING" or "RAIL_FREIGHT" or "GEOPOLITICAL_TRADE" or "CREATIVE_GAMING_IP" or "CIRCULAR_WATER_ENV") => true,
        ("CN", "MARITIME_SHIPPING" or "RAIL_FREIGHT" or "ROAD_LASTMILE_EV" or "CRITICAL_MINERALS" or "NUCLEAR_HYDROGEN") => true,
        ("US", "AVIATION_AIRCARGO" or "AEROSPACE_DEFENSE" or "SOVEREIGN_MONETARY" or "INSURANCE_REITS" or "NUCLEAR_HYDROGEN") => true,
        ("DE", "PORT_ICD_3PL" or "RAIL_FREIGHT" or "GEOPOLITICAL_TRADE" or "PETROCHEM_METALS") => true,
        ("RU", "RAIL_FREIGHT" or "NUCLEAR_HYDROGEN" or "CRITICAL_MINERALS" or "PETROCHEM_METALS") => true,
        ("JP", "CREATIVE_GAMING_IP" or "DEMOGRAPHICS_LABOR" or "MARITIME_SHIPPING" or "NUCLEAR_HYDROGEN") => true,
        ("KR", "MARITIME_SHIPPING" or "CREATIVE_GAMING_IP" or "TELECOM_SUBSEA") => true,
        ("AU", "CRITICAL_MINERALS" or "MARITIME_SHIPPING") => true,
        ("IN", "DEMOGRAPHICS_LABOR" or "MODERN_RETAIL_FMCG" or "RAIL_FREIGHT" or "TELECOM_SUBSEA") => true,
        ("MX", "ROAD_LASTMILE_EV" or "GEOPOLITICAL_TRADE" or "PORT_ICD_3PL") => true,
        ("BR", "MARITIME_SHIPPING" or "CRITICAL_MINERALS" or "CIRCULAR_WATER_ENV") => true,
        ("GB", "INSURANCE_REITS" or "SOVEREIGN_MONETARY" or "CREATIVE_GAMING_IP") => true,
        ("SA", "PETROCHEM_METALS" or "CIRCULAR_WATER_ENV" or "PORT_ICD_3PL") => true,
        ("WORLD", "MARITIME_SHIPPING" or "AVIATION_AIRCARGO" or "CRITICAL_MINERALS" or "NUCLEAR_HYDROGEN" or "GEOPOLITICAL_TRADE") => true,
        _ => false
    };

    private static double ComputeSubShareBase(string geo, SubIndustry sub, int year, bool boosted)
    {
        double baseVal = sub.SectorCode switch
        {
            "TRANSPORT" => ResolveTransportSharePct(geo) / 5.0,
            "SERVICES" => 2.4,
            "ECONOMY" => 2.1,
            "INDUSTRY" => 2.2,
            "SCIENCE" => 1.8,
            "ENERGY" => 1.7,
            _ => 1.5
        };

        if (boosted) baseVal *= 1.55;
        if (year >= 2036 && sub.MaturityStage == "Emerging") baseVal *= 1.28;
        return Math.Round(Math.Max(0.45, baseVal), 2);
    }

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
