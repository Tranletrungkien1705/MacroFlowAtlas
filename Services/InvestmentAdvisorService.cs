using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Bộ máy cố vấn đầu tư lượng hóa cơ hội theo 2 trục tách biệt:
/// (1) Quỹ đạo Kinh tế - Công nghệ Toàn cầu (GlobalTrajectoryScore)
/// (2) Bối cảnh phát triển thực tế tại địa bàn (LocalMaturityNote) — không đánh giá vội hay loại bỏ
/// các lĩnh vực đang định hình toàn cầu như Tài sản số / Tokenization / Web3 chỉ vì độ trễ luật nội địa.
/// </summary>
public class InvestmentAdvisorService : IInvestmentAdvisorService
{
    private readonly AppDbContext _db;

    /// <summary>Khởi tạo InvestmentAdvisorService.</summary>
    public InvestmentAdvisorService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<InvestmentAdvisorResponseDto> EvaluateInvestmentAsync(
        string geoCode,
        int year,
        string scenario = "baseline",
        CancellationToken ct = default)
    {
        var code = string.IsNullOrWhiteSpace(geoCode) ? "VN" : geoCode.Trim().ToUpperInvariant();
        var normScenario = (scenario ?? "baseline").Trim().ToLowerInvariant();
        var node = await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code.ToUpper() == code, ct);
        if (node != null)
        {
            code = node.Code;
        }
        var geoName = node?.Name ?? code;

        var subIndustries = await _db.SubIndustries.AsNoTracking().ToListAsync(ct);

        string effectiveGeo = code;
        var availableGeoMetrics = await _db.SubIndustryMetrics.AsNoTracking()
            .Where(x => x.GeoCode.ToUpper() == effectiveGeo.ToUpper())
            .ToListAsync(ct);

        if (availableGeoMetrics.Count == 0 && node != null && !string.IsNullOrWhiteSpace(node.ParentCode))
        {
            var currentNode = node;
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { code };
            while (!string.IsNullOrWhiteSpace(currentNode?.ParentCode) && visited.Add(currentNode.ParentCode))
            {
                effectiveGeo = currentNode.ParentCode.Trim().ToUpperInvariant();
                availableGeoMetrics = await _db.SubIndustryMetrics.AsNoTracking()
                    .Where(x => x.GeoCode.ToUpper() == effectiveGeo)
                    .ToListAsync(ct);
                if (availableGeoMetrics.Count > 0) break;
                currentNode = await _db.GeoNodes.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Code.ToUpper() == effectiveGeo, ct);
            }
        }

        if (availableGeoMetrics.Count == 0)
        {
            effectiveGeo = code.StartsWith("VN", StringComparison.OrdinalIgnoreCase) ? "VN" : "US";
            availableGeoMetrics = await _db.SubIndustryMetrics.AsNoTracking()
                .Where(x => x.GeoCode == effectiveGeo)
                .ToListAsync(ct);
        }

        int targetYear = availableGeoMetrics.Count > 0
            ? availableGeoMetrics.Select(x => x.Year).Distinct().OrderBy(y => Math.Abs((long)y - year)).First()
            : year;

        var metricMap = availableGeoMetrics
            .Where(x => x.Year == targetYear)
            .ToDictionary(x => x.SubIndustryCode, StringComparer.OrdinalIgnoreCase);

        bool isVietnamOrEme = code.StartsWith("VN", StringComparison.OrdinalIgnoreCase) ||
                              code is "ID" or "IN" or "TH";

        var items = new List<SubIndustryAdviceDto>();

        foreach (var sub in subIndustries)
        {
            metricMap.TryGetValue(sub.Code, out var m);

            double baseScore = m?.InvestmentScore ?? ComputeBaselineScore(sub);
            double globalTrajectory = m?.GlobalTrajectoryScore ?? ComputeGlobalTrajectory(sub);
            double policyScore = m?.PolicySupportScore ?? ComputeBaselinePolicy(sub);
            double growth = m?.GrowthRatePct ?? ComputeBaselineGrowth(sub, year);
            string localNote = !string.IsNullOrWhiteSpace(m?.LocalMaturityNote)
                ? m.LocalMaturityNote
                : BuildLocalMaturityNote(sub, isVietnamOrEme);
            string crowdingRisk = m?.CrowdingOutRisk ?? (sub.MaturityStage == "Declining" ? "Cao" : "Thấp");
            string rationale = m?.Rationale ?? BuildDefaultRationale(sub);

            double scenarioDelta = normScenario switch
            {
                "optimistic" => sub.MaturityStage is "Emerging" or "Growing" ? 6.0 : 2.0,
                "stress" => sub.CapitalIntensity == "Rất cao" ? -4.5 : (sub.Code == "CRYPTO_WEB3" ? -5.0 : 1.5),
                _ => 0
            };

            double yearHorizonBonus = year >= 2027 && sub.MaturityStage == "Emerging" ? 3.5 : 0;
            double finalScore = Math.Round(Math.Clamp(baseScore + scenarioDelta + yearHorizonBonus, 10, 98), 1);
            double finalGlobal = Math.Round(Math.Clamp(globalTrajectory + (normScenario == "optimistic" ? 5.0 : normScenario == "stress" ? -4.0 : 0), 15, 99), 1);
            double finalGrowth = Math.Round(growth + (normScenario == "optimistic" ? 2.1 : normScenario == "stress" ? -1.8 : 0), 2);

            string recommendation;
            if (sub.Code == "CRYPTO_WEB3")
            {
                // Tuân thủ nguyên tắc đi theo kinh tế thế giới: không loại bỏ vội theo độ trễ luật nội địa
                recommendation = "THEO DÕI TOÀN CẦU";
            }
            else if (finalScore >= 72 && finalGlobal >= 65)
            {
                recommendation = "NÊN ĐẦU TƯ";
            }
            else if (sub.MaturityStage == "Declining" || finalScore < 42)
            {
                recommendation = "TRÁNH / CHUYỂN ĐỔI";
            }
            else
            {
                recommendation = "THEO DÕI";
            }

            items.Add(new SubIndustryAdviceDto
            {
                SubIndustryCode = sub.Code,
                SubIndustryName = sub.Name,
                SectorCode = sub.SectorCode,
                MaturityStage = sub.MaturityStage,
                AvgMarginPct = sub.AvgMarginPct,
                GrowthRatePct = finalGrowth,
                InvestmentScore = finalScore,
                GlobalTrajectoryScore = finalGlobal,
                PolicySupportScore = Math.Round(policyScore, 1),
                LocalMaturityNote = localNote,
                CrowdingOutRisk = crowdingRisk,
                Recommendation = recommendation,
                Rationale = rationale
            });
        }

        var topInvest = items
            .Where(x => x.Recommendation == "NÊN ĐẦU TƯ")
            .OrderByDescending(x => x.InvestmentScore)
            .ToList();

        var watchList = items
            .Where(x => x.Recommendation is "THEO DÕI" or "THEO DÕI TOÀN CẦU")
            .OrderByDescending(x => x.CodeScoreForSort())
            .ToList();

        var avoidList = items
            .Where(x => x.Recommendation == "TRÁNH / CHUYỂN ĐỔI")
            .OrderBy(x => x.InvestmentScore)
            .ToList();

        string policySummary = isVietnamOrEme
            ? $"Tại {geoName} ({year}), động lực thực tế tập trung vào Hạ tầng giao thông, Khu công nghiệp, Bán dẫn và Logistics xuất khẩu; đồng thời các xu hướng tài chính số toàn cầu (Tokenization, Stablecoin thanh toán, RWA) được đặt ở chế độ theo dõi mở theo kinh tế thế giới."
            : $"Tại {geoName} ({year}), dòng vốn toàn cầu dẫn dắt bởi AI tác nhân, Bán dẫn, Năng lượng sạch và Tài chính số chuẩn hóa thể chế.";

        string topNames = string.Join(", ", topInvest.Take(3).Select(x => x.SubIndustryName));
        string shiftNames = string.Join(", ", avoidList.Take(2).Select(x => x.SubIndustryName));

        return new InvestmentAdvisorResponseDto
        {
            GeoCode = code,
            GeoName = geoName,
            Year = year,
            Scenario = normScenario,
            PolicyFocusSummary = policySummary,
            TopInvest = topInvest,
            WatchList = watchList,
            AvoidList = avoidList,
            Roadmap1To3Years = $"Giai đoạn 1–3 năm: Tập trung nguồn lực vào các ngành cộng hưởng thực ({topNames}). Với Tài sản số & Web3, giữ trạng thái theo dõi quỹ đạo thế giới (ETF/RWA/MiCA) thay vì kết luận cực đoan.",
            Roadmap3To10Years = $"Giai đoạn 3–10 năm (tới 2036): Từng bước chuyển đổi khỏi nhóm thâm dụng lao động giá trị thấp ({shiftNames}) sang AI tự động hóa, Bán dẫn, Tín chỉ Carbon và Y tế cá nhân hóa."
        };
    }

    private static double ComputeBaselineScore(SubIndustry sub)
    {
        if (sub.Code == "CRYPTO_WEB3") return 64;
        return sub.MaturityStage switch
        {
            "Emerging" => 81,
            "Growing" => 76,
            "Mature" => 58,
            _ => 37
        };
    }

    private static double ComputeGlobalTrajectory(SubIndustry sub) => sub.Code switch
    {
        "AI_AUTOMATION" => 94,
        "SEMICONDUCTOR" => 92,
        "SOLAR_WIND" or "EV_BATTERY_STORAGE" or "CARBON_CREDITS" => 88,
        "CRYPTO_WEB3" => 68,
        "ELECTRONICS_ASSEMBLY" => 36,
        _ => sub.MaturityStage is "Emerging" or "Growing" ? 80 : 54
    };

    private static double ComputeBaselinePolicy(SubIndustry sub)
    {
        if (sub.Code == "CRYPTO_WEB3") return 15;
        if (sub.Code is "INFRASTRUCTURE_HIGHWAY" or "INDUSTRIAL_PARKS" or "SEMICONDUCTOR" or "GREEN_MATERIALS" or "SMART_COLD_LOGISTICS")
            return 78;
        return sub.MaturityStage == "Declining" ? -25 : 35;
    }

    private static double ComputeBaselineGrowth(SubIndustry sub, int year)
    {
        double baseG = sub.MaturityStage switch
        {
            "Emerging" => 14.5,
            "Growing" => 9.8,
            "Mature" => 4.2,
            _ => 1.5
        };
        if (sub.Code == "CRYPTO_WEB3") baseG = 11.2;
        if (year >= 2027 && sub.Code is "AI_AUTOMATION" or "SEMICONDUCTOR" or "CARBON_CREDITS")
            baseG += 3.0;
        return baseG;
    }

    private static string BuildLocalMaturityNote(SubIndustry sub, bool isVn)
    {
        if (sub.Code == "CRYPTO_WEB3")
            return "Chưa đánh giá vội theo luật nội địa — theo dõi xu hướng thể chế hóa, ETF & RWA Tokenization toàn cầu (Mỹ, EU MiCA, Singapore, UAE).";
        if (isVn && sub.Code is "INFRASTRUCTURE_HIGHWAY" or "INDUSTRIAL_PARKS" or "SEMICONDUCTOR")
            return "Đang trong pha tăng tốc giải ngân và thu hút FDI chiến lược.";
        return "Vận hành theo chu kỳ cung cầu thị trường mở.";
    }

    private static string BuildDefaultRationale(SubIndustry sub)
    {
        if (sub.Code == "CRYPTO_WEB3")
            return "Kinh tế thế giới đang chuyển dịch từ đầu cơ thuần túy sang Tokenization tài sản thực (RWA) và thanh toán xuyên biên giới; cần theo dõi mở theo nhịp độ toàn cầu, không đóng khung theo độ trễ pháp lý cục bộ.";
        if (sub.Code == "ELECTRONICS_ASSEMBLY")
            return "Gia công lắp ráp đơn thuần biên lợi nhuận mỏng, dễ bị tự động hóa và cạnh tranh chi phí thay thế; cần chuyển dịch lên Bán dẫn / Cơ khí chính xác.";
        return $"Tăng trưởng tích cực với biên lợi nhuận ~{sub.AvgMarginPct:0.#}% ({sub.Description}).";
    }
}

internal static class SubIndustryAdviceSortExtensions
{
    public static double CodeScoreForSort(this SubIndustryAdviceDto item) =>
        item.SubIndustryCode == "CRYPTO_WEB3" ? Math.Max(item.InvestmentScore, item.GlobalTrajectoryScore) + 20 : item.InvestmentScore;
}
