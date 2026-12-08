using MacroFlowAtlas.Data;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Bộ máy Mô phỏng Cú sốc Vĩ mô Tương tác (Interactive Macro Scenario &amp; Shock Simulator).
/// Tính toán tức thời tác động lan tỏa của Tỷ giá USD/VND, CNY/VND, Giá cước Biển, Thuế quan,
/// Giá dầu Brent &amp; Lãi suất lên 9 ngành vĩ mô và biên lợi nhuận hàng hóa (không ghi đè DB gốc).
/// </summary>
public sealed class MacroScenarioSimulatorService
{
    private readonly AppDbContext _db;

    public MacroScenarioSimulatorService(AppDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<MacroShockPresetDto> GetPresets() => new List<MacroShockPresetDto>
    {
        new()
        {
            Code = "SHOCK_VN_EXPORT_2026",
            Name = "Sốc Tổng hợp (USD/VND +5%, Freight +30%, Tariff +15%)",
            Description = "Kịch bản căng thẳng thương mại: VND mất giá 5%, cước tàu tăng 30%, thuế nhập khẩu đối ứng +15%.",
            Parameters = new MacroShockRequest
            {
                GeoCode = "VN",
                Year = 2026,
                UsdVndChangePct = 5.0,
                CnyVndChangePct = 3.0,
                FreightSpikePct = 30.0,
                TariffShockPct = 15.0,
                OilPriceChangePct = 8.0,
                InterestRateBps = 50
            }
        },
        new()
        {
            Code = "RED_SEA_FREIGHT_SPIKE",
            Name = "Khủng hoảng Vận tải Biển Đỏ (Freight +45%, Oil +25%)",
            Description = "Tắc nghẽn tuyến Suez làm cước container vọt +45% và dầu Brent tăng +25%, đội chi phí CIF.",
            Parameters = new MacroShockRequest
            {
                GeoCode = "VN",
                Year = 2026,
                UsdVndChangePct = 2.0,
                CnyVndChangePct = 1.5,
                FreightSpikePct = 45.0,
                TariffShockPct = 0.0,
                OilPriceChangePct = 25.0,
                InterestRateBps = 25
            }
        },
        new()
        {
            Code = "CBAM_CARBON_TARIFF",
            Name = "Thuế Carbon EU CBAM & Hàng rào Xanh (Tariff +12%, Freight +15%)",
            Description = "Áp lực truy xuất phát thải & thuế biên giới carbon đối với thép, xi măng, dệt may và da giày.",
            Parameters = new MacroShockRequest
            {
                GeoCode = "VN",
                Year = 2026,
                UsdVndChangePct = 1.5,
                CnyVndChangePct = 0.5,
                FreightSpikePct = 15.0,
                TariffShockPct = 12.0,
                OilPriceChangePct = 10.0,
                InterestRateBps = 0
            }
        },
        new()
        {
            Code = "FED_EASING_TAILWIND",
            Name = "Fed Giảm Lãi suất & FDI Tăng tốc (-100 bps, Freight -10%)",
            Description = "Kịch bản thuận lợi: chi phí vốn giảm 100 bps, cước biển hạ nhiệt, dòng vốn FDI dịch chuyển mạnh.",
            Parameters = new MacroShockRequest
            {
                GeoCode = "VN",
                Year = 2026,
                UsdVndChangePct = -2.0,
                CnyVndChangePct = -1.5,
                FreightSpikePct = -10.0,
                TariffShockPct = -2.0,
                OilPriceChangePct = -8.0,
                InterestRateBps = -100
            }
        }
    };

    public async Task<MacroShockSimulationResultDto> SimulateAsync(
        MacroShockRequest req,
        CancellationToken ct = default)
    {
        var requestedGeo = string.IsNullOrWhiteSpace(req.GeoCode) ? "VN" : req.GeoCode.Trim().ToUpperInvariant();
        var geoNode = await _db.GeoNodes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code.ToUpper() == requestedGeo, ct)
            ?? await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code == "VN", ct)
            ?? await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code == "WORLD", ct);

        var geoCode = geoNode?.Code ?? "VN";
        var geoName = geoNode?.Name ?? geoCode;

        var availableYears = await _db.SectorAnnualMetrics.AsNoTracking()
            .Where(m => m.GeoCode == geoCode)
            .Select(m => m.Year)
            .Distinct()
            .ToListAsync(ct);

        if (availableYears.Count == 0 && geoCode != "WORLD")
        {
            geoCode = "WORLD";
            geoName = "Toàn cầu";
            availableYears = await _db.SectorAnnualMetrics.AsNoTracking()
                .Where(m => m.GeoCode == "WORLD")
                .Select(m => m.Year)
                .Distinct()
                .ToListAsync(ct);
        }

        var targetYear = availableYears.Count == 0
            ? req.Year
            : availableYears.Contains(req.Year)
                ? req.Year
                : availableYears.OrderBy(y => Math.Abs((long)y - req.Year)).First();

        var metrics = await _db.SectorAnnualMetrics.AsNoTracking()
            .Where(m => m.GeoCode == geoCode && m.Year == targetYear)
            .ToListAsync(ct);

        var sectorMap = await _db.Sectors.AsNoTracking()
            .ToDictionaryAsync(s => s.Code, StringComparer.OrdinalIgnoreCase, ct);

        var sectorImpacts = new List<ShockSectorImpactDto>();
        foreach (var m in metrics)
        {
            sectorMap.TryGetValue(m.SectorCode, out var sec);
            var (growthDelta, channel) = ComputeSectorShockDelta(m.SectorCode, req);
            var simGrowth = Math.Round(m.GrowthRatePct + growthDelta, 2);
            var gdpMultiplier = 1.0 + (growthDelta / 100.0);
            var simGdp = Math.Round(Math.Max(0.1, m.GdpBillionUsd * gdpMultiplier), 2);
            var gdpDelta = Math.Round(simGdp - m.GdpBillionUsd, 2);

            var verdict = growthDelta >= 0.4
                ? "Hưởng lợi"
                : growthDelta <= -1.2
                    ? "Rủi ro cao"
                    : growthDelta < -0.2
                        ? "Chịu áp lực"
                        : "Trung tính";

            sectorImpacts.Add(new ShockSectorImpactDto
            {
                SectorCode = m.SectorCode,
                SectorName = sec?.Name ?? m.SectorCode,
                ColorHex = sec?.ColorHex ?? "#38bdf8",
                BaselineGrowthPct = Math.Round(m.GrowthRatePct, 2),
                SimulatedGrowthPct = simGrowth,
                GrowthDeltaPct = Math.Round(growthDelta, 2),
                BaselineGdpUsdBn = Math.Round(m.GdpBillionUsd, 2),
                SimulatedGdpUsdBn = simGdp,
                GdpDeltaUsdBn = gdpDelta,
                ImpactVerdict = verdict,
                TransmissionChannel = channel
            });
        }

        sectorImpacts = sectorImpacts.OrderBy(s => s.GrowthDeltaPct).ToList();

        var allProducts = await _db.EconomicProducts.AsNoTracking()
            .OrderByDescending(p => p.Cagr2026To2036Pct)
            .ToListAsync(ct);

        var regionalProducts = allProducts
            .Where(p => geoCode == "WORLD" ||
                        p.PrimaryRegions.Contains(geoCode, StringComparison.OrdinalIgnoreCase) ||
                        p.PrimaryRegions.Contains("WORLD", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (regionalProducts.Count == 0) regionalProducts = allProducts;

        var impactedProducts = regionalProducts.Select(p =>
        {
            var (costPressure, fxNet, tariffHit) = ComputeProductShockComponents(p, req);
            var marginDelta = Math.Round(fxNet - costPressure - tariffHit, 2);
            var simMargin = Math.Round(p.GrossMarginPct + marginDelta, 2);
            var simCagr = Math.Round(p.Cagr2026To2036Pct + marginDelta * 0.28, 2);
            var stressVerdict = simMargin < 8.0 || marginDelta <= -7.0
                ? "Báo động biên"
                : marginDelta <= -2.0
                    ? "Chịu áp lực"
                    : marginDelta >= 1.0
                        ? "Hưởng lợi"
                        : "Trung tính";

            return new ShockProductImpactDto
            {
                ProductCode = p.Code,
                NameVi = p.NameVi,
                HsCode = p.HsCode,
                SectorCode = p.SectorCode,
                BaselineGrossMarginPct = Math.Round(p.GrossMarginPct, 1),
                CostPressurePct = Math.Round(costPressure, 2),
                FxNetEffectPct = Math.Round(fxNet, 2),
                TariffHitPct = Math.Round(tariffHit, 2),
                SimulatedGrossMarginPct = simMargin,
                MarginDeltaPct = marginDelta,
                SimulatedCagrPct = simCagr,
                StressVerdict = stressVerdict
            };
        }).OrderBy(x => x.MarginDeltaPct).ToList();

        var baseTotalGdp = Math.Round(sectorImpacts.Sum(s => s.BaselineGdpUsdBn), 2);
        var simTotalGdp = Math.Round(sectorImpacts.Sum(s => s.SimulatedGdpUsdBn), 2);
        var gdpDeltaTotal = Math.Round(simTotalGdp - baseTotalGdp, 2);
        var avgBaseMargin = impactedProducts.Count > 0 ? Math.Round(impactedProducts.Average(p => p.BaselineGrossMarginPct), 1) : 0;
        var avgSimMargin = impactedProducts.Count > 0 ? Math.Round(impactedProducts.Average(p => p.SimulatedGrossMarginPct), 1) : 0;

        var severityScore = Math.Clamp(
            Math.Abs(req.UsdVndChangePct) * 2.2 +
            Math.Abs(req.CnyVndChangePct) * 1.4 +
            Math.Max(0, req.FreightSpikePct) * 0.55 +
            Math.Max(0, req.TariffShockPct) * 1.65 +
            Math.Max(0, req.OilPriceChangePct) * 0.45 +
            Math.Max(0, req.InterestRateBps) * 0.04,
            0, 100);
        severityScore = Math.Round(severityScore, 1);

        var riskTier = severityScore >= 65
            ? "Báo động hệ thống"
            : severityScore >= 40
                ? "Căng thẳng cao"
                : severityScore >= 18
                    ? "Cần phòng vệ"
                    : "Ổn định";

        var hardestSector = sectorImpacts.FirstOrDefault();
        var topWinner = sectorImpacts.LastOrDefault();

        var narrative = $"Mô phỏng trên {geoName} ({targetYear}) với chỉ số Sốc {severityScore}/100 ({riskTier}): " +
                        $"GDP kịch bản đạt ${simTotalGdp:N1}B (chênh {gdpDeltaTotal:+#,##0.0;-#,##0.0;0.0}B USD). " +
                        (hardestSector != null ? $"Ngành chịu áp lực lớn nhất là {hardestSector.SectorName} ({hardestSector.GrowthDeltaPct:+0.00;-0.00;0.00} điểm % tăng trưởng). " : "") +
                        (topWinner != null ? $"Điểm sáng phòng vệ là {topWinner.SectorName} ({topWinner.GrowthDeltaPct:+0.00;-0.00;0.00} điểm %)." : "");

        return new MacroShockSimulationResultDto
        {
            GeoCode = geoCode,
            GeoName = geoName,
            Year = targetYear,
            AppliedShock = req,
            ShockSeverityScore = severityScore,
            RiskTier = riskTier,
            BaselineTotalGdpUsdBn = baseTotalGdp,
            SimulatedTotalGdpUsdBn = simTotalGdp,
            TotalGdpDeltaUsdBn = gdpDeltaTotal,
            AvgBaselineMarginPct = avgBaseMargin,
            AvgSimulatedMarginPct = avgSimMargin,
            SummaryNarrativeVi = narrative,
            ImpactedSectors = sectorImpacts,
            ImpactedProducts = impactedProducts,
            MitigationActions = BuildMitigations(req)
        };
    }

    private static (double DeltaPct, string Channel) ComputeSectorShockDelta(string sectorCode, MacroShockRequest s)
    {
        var usd = s.UsdVndChangePct;
        var cny = s.CnyVndChangePct;
        var freight = s.FreightSpikePct;
        var tariff = s.TariffShockPct;
        var oil = s.OilPriceChangePct;
        var bps = s.InterestRateBps / 100.0; // % điểm lãi suất

        return sectorCode.ToUpperInvariant() switch
        {
            "INDUSTRY" => (
                usd * 0.14 - cny * 0.12 - freight * 0.045 - tariff * 0.19 - oil * 0.03 - bps * 0.45,
                "Thuận lợi tỷ giá xuất khẩu bù trừ phần nào áp lực thuế quan Mỹ/EU & chi phí linh kiện nhập + cước biển."
            ),
            "AGRICULTURE" => (
                usd * 0.18 - freight * 0.035 - tariff * 0.10 - oil * 0.025 - bps * 0.25,
                "Nông thủy sản xuất khẩu thu USD hưởng lợi tỷ giá, nhạy cảm với giá cước container lạnh & thuế kiểm dịch."
            ),
            "TRANSPORT" => (
                freight * 0.065 - oil * 0.055 - tariff * 0.09 + usd * 0.05 - bps * 0.35,
                "Hãng vận tải hưởng lợi giá cước giao ngay tăng nhưng bị xói mòn bởi giá dầu nhiên liệu & sụt sản lượng thuế quan."
            ),
            "ENERGY" => (
                oil * 0.04 - usd * 0.09 - cny * 0.05 - bps * 0.55 - tariff * 0.04,
                "Chi phí nhập than/LNG theo USD và lãi suất đầu tư lưới/điện gió làm co biên nếu tỷ giá & lãi suất tăng."
            ),
            "CONSTRUCTION" => (
                -usd * 0.08 - cny * 0.08 - freight * 0.02 - tariff * 0.05 - oil * 0.02 - bps * 0.95,
                "Nhạy cảm rất cao với chi phí tín dụng (bps) và giá vật liệu/thiết bị nhập khẩu."
            ),
            "SCIENCE" => (
                usd * 0.16 - freight * 0.01 - tariff * 0.08 - bps * 0.30,
                "Phần mềm, bán dẫn & dịch vụ AI thu ngoại tệ ít chịu phí vận tải biển, hưởng lợi dịch chuyển FDI nearshoring."
            ),
            "SERVICES" => (
                usd * 0.08 - freight * 0.015 - tariff * 0.05 - oil * 0.015 - bps * 0.40,
                "Dịch vụ xuất khẩu B2B chống chịu tốt hơn sản xuất vật lý trước cước biển và thuế quan hàng hóa."
            ),
            "HEALTHCARE" => (
                -usd * 0.07 - cny * 0.05 - freight * 0.01 - tariff * 0.02 - bps * 0.20,
                "Chi phí nhập khẩu dược chất (API) & thiết bị y tế tăng theo USD/VND nhưng cầu y tế thiết yếu ít co giãn."
            ),
            _ => (
                usd * 0.05 - freight * 0.02 - tariff * 0.07 - oil * 0.02 - bps * 0.60,
                "Tổng cầu tín dụng, tiêu dùng nội địa & dòng vốn đầu tư điều chỉnh theo mặt bằng lãi suất và thương mại."
            )
        };
    }

    private static (double CostPressure, double FxNet, double TariffHit) ComputeProductShockComponents(EconomicProduct p, MacroShockRequest s)
    {
        var isServiceOrDigital = p.SectorCode is "SCIENCE" or "SERVICES" or "HEALTHCARE" &&
                                 string.IsNullOrWhiteSpace(p.HsCode);
        var isExportFromVn = p.PrimaryRegions.Contains("VN", StringComparison.OrdinalIgnoreCase) &&
                             !p.ImportHub.Contains("Việt Nam", StringComparison.OrdinalIgnoreCase);

        var freightWeight = isServiceOrDigital ? 0.02 : (p.SectorCode is "CONSTRUCTION" or "AGRICULTURE" or "INDUSTRY" ? 0.12 : 0.08);
        var oilWeight = isServiceOrDigital ? 0.01 : 0.05;
        var rateWeight = p.SectorCode is "CONSTRUCTION" or "ENERGY" ? 0.8 : 0.35;

        var costPressure = Math.Max(0, s.FreightSpikePct) * freightWeight
                           + Math.Max(0, s.OilPriceChangePct) * oilWeight
                           + Math.Max(0, s.InterestRateBps / 100.0) * rateWeight
                           + Math.Max(0, s.CnyVndChangePct) * (p.ExportHub.Contains("Trung Quốc", StringComparison.OrdinalIgnoreCase) ? 0.45 : 0.15);

        if (s.FreightSpikePct < 0) costPressure += s.FreightSpikePct * freightWeight * 0.7;

        var fxNet = isExportFromVn
            ? s.UsdVndChangePct * 0.36 - Math.Max(0, s.CnyVndChangePct) * 0.12
            : -s.UsdVndChangePct * 0.22 - Math.Max(0, s.CnyVndChangePct) * 0.18;

        var tariffExposure = isServiceOrDigital ? 0.12 : (p.SectorCode is "INDUSTRY" or "ENERGY" or "AGRICULTURE" ? 0.38 : 0.22);
        var tariffHit = s.TariffShockPct * tariffExposure;

        return (costPressure, fxNet, tariffHit);
    }

    private static List<string> BuildMitigations(MacroShockRequest s)
    {
        var list = new List<string>();
        if (s.UsdVndChangePct >= 3.0 || s.CnyVndChangePct >= 2.0)
        {
            list.Add("FX Hedging: Sử dụng hợp đồng kỳ hạn (Forward) 60–90 ngày cho dòng tiền nhập linh kiện 1688/CNY và giữ tỷ trọng doanh thu xuất khẩu USD >= 40%.");
        }
        if (s.FreightSpikePct >= 15.0)
        {
            list.Add("Logistics Rerouting: Chốt hợp đồng cước dài hạn (Contract Rate) qua cảng Cái Mép / Lạch Huyện hoặc kết hợp đường sắt liên vận Á–Âu giảm 18% độ trễ.");
        }
        if (s.TariffShockPct >= 8.0)
        {
            list.Add("FTA Rules of Origin: Tối ưu tỷ lệ giá trị khu vực RVC (>= 40%) và chuẩn hóa C/O Form E, EUR.1 (EVFTA), CPTPP để hưởng thuế suất 0–5% thay vì MFN.");
        }
        if (s.InterestRateBps >= 25)
        {
            list.Add("Cấu trúc vốn: Ưu tiên tài chính chuỗi cung ứng (SCF) ngắn hạn và tránh đòn bẩy vượt 1.5x EBITDA ở mảng xây dựng/tồn kho chậm.");
        }
        if (list.Count == 0)
        {
            list.Add("Môi trường thuận lợi: Tăng tốc giải ngân nâng cấp tự động hóa, R&D bán dẫn và mở rộng đơn hàng xuất khẩu sang EU/ASEAN.");
        }
        return list;
    }
}
