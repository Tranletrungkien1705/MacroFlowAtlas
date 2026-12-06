using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Bộ máy dự báo 10 năm tương lai (2027-2036) sử dụng Holt-Winters giảm chấn kết hợp ma trận co giãn liên ngành
/// và 3 kịch bản (baseline, optimistic, stress) cùng biên tin cậy P10/P50/P90.
/// </summary>
public class ForecastEngineService : IForecastEngineService
{
    private static readonly SemaphoreSlim _recomputeLock = new(1, 1);
    private readonly AppDbContext _db;

    /// <summary>
    /// Khởi tạo ForecastEngineService.
    /// </summary>
    /// <param name="db">Ngữ cảnh cơ sở dữ liệu.</param>
    public ForecastEngineService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<ForecastSeriesResponseDto> GetForecastSeriesAsync(
        string geoCode,
        string sectorCode,
        string scenario = "baseline",
        CancellationToken ct = default)
    {
        var code = string.IsNullOrWhiteSpace(geoCode) ? "VN" : geoCode.Trim().ToUpperInvariant();
        var sec = string.IsNullOrWhiteSpace(sectorCode) || sectorCode.Equals("ALL", StringComparison.OrdinalIgnoreCase)
            ? "SERVICES"
            : sectorCode.Trim().ToUpperInvariant();
        var normScenario = NormalizeScenario(scenario);

        var node = await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code.ToUpper() == code, ct);
        if (node == null)
        {
            node = await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code == "VN", ct);
            code = node?.Code ?? "VN";
        }
        else
        {
            code = node.Code;
        }

        var sector = await _db.Sectors.AsNoTracking().FirstOrDefaultAsync(x => x.Code == sec, ct);

        // Lấy dữ liệu lịch sử (nếu địa bàn cấp con chưa có chuỗi năm, đi ngược toàn bộ cây ParentCode để kế thừa)
        var rawHistory = new List<SectorAnnualMetric>();
        string historyGeo = code;
        var currentNode = node;
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        while (!string.IsNullOrWhiteSpace(historyGeo) && visited.Add(historyGeo))
        {
            rawHistory = await _db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.GeoCode.ToUpper() == historyGeo.ToUpper() && x.SectorCode == sec && !x.IsForecast && x.Year <= 2026)
                .OrderBy(x => x.Year)
                .ToListAsync(ct);

            if (rawHistory.Count > 0)
            {
                break;
            }

            if (currentNode == null || !currentNode.Code.Equals(historyGeo, StringComparison.OrdinalIgnoreCase))
            {
                currentNode = await _db.GeoNodes.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Code.ToUpper() == historyGeo.ToUpper(), ct);
            }

            if (!string.IsNullOrWhiteSpace(currentNode?.ParentCode))
            {
                historyGeo = currentNode.ParentCode.Trim().ToUpperInvariant();
            }
            else
            {
                var lastDash = historyGeo.LastIndexOf('-');
                historyGeo = lastDash > 0 ? historyGeo[..lastDash] : string.Empty;
            }
        }

        // Tính hệ số lan tỏa từ Khoa học, Kinh tế & Năng lượng (ưu tiên chính địa bàn, fallback về historyGeo)
        var driverMetrics = await _db.SectorAnnualMetrics.AsNoTracking()
            .Where(x => x.GeoCode.ToUpper() == code && x.Year == 2026 && (x.SectorCode == "SCIENCE" || x.SectorCode == "ECONOMY" || x.SectorCode == "ENERGY"))
            .ToListAsync(ct);
        if (driverMetrics.Count == 0 && !string.IsNullOrWhiteSpace(historyGeo) && !historyGeo.Equals(code, StringComparison.OrdinalIgnoreCase))
        {
            driverMetrics = await _db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.GeoCode.ToUpper() == historyGeo.ToUpper() && x.Year == 2026 && (x.SectorCode == "SCIENCE" || x.SectorCode == "ECONOMY" || x.SectorCode == "ENERGY"))
                .ToListAsync(ct);
        }
        double crossSectorSpillover = driverMetrics.Count > 0
            ? driverMetrics.Average(x => x.GrowthRatePct) * 0.14
            : 0.75;

        var modernHistory = rawHistory.Where(x => x.Year >= 1986).ToList();
        if (modernHistory.Count == 0)
        {
            modernHistory = rawHistory;
        }

        var points = modernHistory.Select(m => new ForecastPointDto
        {
            Year = m.Year,
            IndexValue = Math.Round(m.IndexValue, 1),
            GdpBillionUsd = Math.Round(m.GdpBillionUsd, 2),
            GrowthRatePct = Math.Round(m.GrowthRatePct, 2),
            P10 = Math.Round(m.IndexValue, 1),
            P50 = Math.Round(m.IndexValue, 1),
            P90 = Math.Round(m.IndexValue, 1),
            ServiceImpactScore = Math.Round(m.ServiceImpactScore, 1),
            IsForecast = false
        }).ToList();

        var forecastPoints = Compute10YearForecast(modernHistory, sec, normScenario, crossSectorSpillover);
        points.AddRange(forecastPoints);

        double startVal = forecastPoints.FirstOrDefault()?.P50 ?? 100;
        double endVal = forecastPoints.LastOrDefault()?.P50 ?? 100;
        double cagr = startVal > 0
            ? (Math.Pow(endVal / startVal, 1.0 / 9.0) - 1.0) * 100.0
            : 0;

        return new ForecastSeriesResponseDto
        {
            GeoCode = code,
            GeoName = node?.Name ?? code,
            SectorCode = sec,
            SectorName = sector?.Name ?? sec,
            Scenario = normScenario,
            ScenarioDescription = GetScenarioDescription(normScenario),
            ForecastCagrPct = Math.Round(cagr, 2),
            Points = points
        };
    }

    /// <inheritdoc />
    public async Task<int> RecomputeAndPersistAsync(
        string? geoCode,
        string scenario = "baseline",
        CancellationToken ct = default)
    {
        await _recomputeLock.WaitAsync(ct);
        try
        {
            var normScenario = NormalizeScenario(scenario);
            var sectors = await _db.Sectors.AsNoTracking().Select(s => s.Code).ToListAsync(ct);

            List<string> targetGeos;
            if (!string.IsNullOrWhiteSpace(geoCode))
            {
                targetGeos = new List<string> { geoCode.Trim().ToUpperInvariant() };
            }
            else
            {
                targetGeos = await _db.GeoNodes.AsNoTracking()
                    .Where(g => g.Level <= 2)
                    .Select(g => g.Code)
                    .ToListAsync(ct);
            }

            // Nạp toàn bộ dữ liệu 1986-2036 cho tất cả targetGeos trong 1 truy vấn duy nhất (thay vì ~480 truy vấn tuần tự)
            var allMetrics = await _db.SectorAnnualMetrics
                .Where(x => targetGeos.Contains(x.GeoCode) && x.Year >= 1986 && x.Year <= 2036)
                .ToListAsync(ct);

            var byGeo = allMetrics
                .GroupBy(x => x.GeoCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            int affected = 0;

            foreach (var gCode in targetGeos)
            {
                if (!byGeo.TryGetValue(gCode, out var geoRows)) continue;

                var driverMetrics = geoRows
                    .Where(x => x.Year == 2026 && (x.SectorCode == "SCIENCE" || x.SectorCode == "ECONOMY"))
                    .ToList();
                double spillover = driverMetrics.Count > 0 ? driverMetrics.Average(x => x.GrowthRatePct) * 0.14 : 0.7;

                var bySector = geoRows
                    .GroupBy(x => x.SectorCode, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

                foreach (var sec in sectors)
                {
                    if (!bySector.TryGetValue(sec, out var secRows)) continue;

                    var history = secRows
                        .Where(x => !x.IsForecast && x.Year >= 1986 && x.Year <= 2026)
                        .OrderBy(x => x.Year)
                        .ToList();

                    if (history.Count == 0) continue;

                    var projected = Compute10YearForecast(history, sec, normScenario, spillover);
                    var byYear = secRows
                        .Where(x => x.Year >= 2027 && x.Year <= 2036)
                        .ToDictionary(x => x.Year);

                    foreach (var fp in projected)
                    {
                        if (byYear.TryGetValue(fp.Year, out var row))
                        {
                            row.IndexValue = fp.P50;
                            row.GdpBillionUsd = fp.GdpBillionUsd;
                            row.GrowthRatePct = fp.GrowthRatePct;
                            row.ServiceImpactScore = fp.ServiceImpactScore;
                            row.ConfidenceLow = fp.P10;
                            row.ConfidenceHigh = fp.P90;
                            row.IsForecast = true;
                            row.SourceNote = $"Holt-Winters ({normScenario})";
                        }
                        else
                        {
                            var created = new SectorAnnualMetric
                            {
                                GeoCode = gCode,
                                SectorCode = sec,
                                Year = fp.Year,
                                IndexValue = fp.P50,
                                GdpBillionUsd = fp.GdpBillionUsd,
                                GrowthRatePct = fp.GrowthRatePct,
                                EmploymentSharePct = history.Last().EmploymentSharePct,
                                ServiceImpactScore = fp.ServiceImpactScore,
                                IsForecast = true,
                                ConfidenceLow = fp.P10,
                                ConfidenceHigh = fp.P90,
                                SourceNote = $"Holt-Winters ({normScenario})"
                            };
                            _db.SectorAnnualMetrics.Add(created);
                            byYear[fp.Year] = created;
                        }
                        affected++;
                    }
                }
            }

            await _db.SaveChangesAsync(ct);
            return affected;
        }
        finally
        {
            _recomputeLock.Release();
        }
    }

    /// <summary>
    /// Tính toán chuỗi dự báo 10 năm (2027-2036) bằng Holt-Winters giảm chấn kết hợp tham số kịch bản.
    /// </summary>
    private static List<ForecastPointDto> Compute10YearForecast(
        List<SectorAnnualMetric> history,
        string sectorCode,
        string scenario,
        double crossSectorSpillover)
    {
        var anchor = history.LastOrDefault() ?? new SectorAnnualMetric
        {
            Year = 2026,
            IndexValue = 320,
            GdpBillionUsd = 50,
            GrowthRatePct = 5.0,
            ServiceImpactScore = 70
        };

        // Holt-Winters Damped Trend trên chuỗi lịch sử hiện đại
        const double alpha = 0.48;
        const double beta = 0.28;
        const double phi = 0.88;

        double level = history.FirstOrDefault()?.IndexValue ?? anchor.IndexValue;
        double trend = history.Count >= 2
            ? (anchor.IndexValue - level) / Math.Max(1, history.Count - 1)
            : anchor.IndexValue * (anchor.GrowthRatePct / 100.0);

        for (int i = 1; i < history.Count; i++)
        {
            double prevLevel = level;
            double obs = history[i].IndexValue;
            level = alpha * obs + (1 - alpha) * (prevLevel + phi * trend);
            trend = beta * (level - prevLevel) + (1 - beta) * phi * trend;
        }

        double baseGrowthRate = Math.Clamp(anchor.GrowthRatePct * 0.72, -2.0, 7.2);
        if (sectorCode == "SERVICES" || sectorCode == "SCIENCE")
        {
            baseGrowthRate += crossSectorSpillover * 0.25;
        }

        (double driftMult, double annualBonus, double bandSpread) = scenario switch
        {
            "optimistic" => (1.26, 1.45, 0.85),
            "stress" => (0.48, -1.75, 1.55),
            _ => (0.92, 0.15, 1.0)
        };

        var result = new List<ForecastPointDto>();
        double currentIndex = anchor.IndexValue;
        double currentGdp = Math.Max(0.2, anchor.GdpBillionUsd);
        double currentImpact = anchor.ServiceImpactScore;

        for (int h = 1; h <= 10; h++)
        {
            int forecastYear = 2026 + h;
            double damping = Math.Pow(phi, h);

            // Kịch bản stress chịu sốc mạnh 2027-2029 rồi phục hồi dần từ 2030
            double scenarioShock = scenario == "stress" && h <= 3
                ? annualBonus * (1.2 - 0.15 * h)
                : (scenario == "stress" ? 0.55 : annualBonus);

            double hwImpliedPct = currentIndex > 1
                ? ((trend * damping) / currentIndex) * 100.0
                : baseGrowthRate;

            double projectedGrowth = Math.Clamp(
                (baseGrowthRate * 0.65 + hwImpliedPct * 0.35) * driftMult + scenarioShock * 0.75,
                -4.5,
                11.5);

            currentIndex = Math.Clamp(currentIndex * (1.0 + projectedGrowth / 100.0), 10, 1000);
            currentGdp = Math.Round(currentGdp * (1.0 + projectedGrowth / 100.0), 2);
            currentImpact = Math.Clamp(currentImpact + projectedGrowth * 0.35, 10, 99.5);

            // Khoảng bất định P10 - P90 mở rộng theo căn bậc hai của chân trời dự báo h
            double sigma = Math.Max(4.5, currentIndex * (0.028 * Math.Sqrt(h) * bandSpread));
            double p10 = Math.Round(Math.Max(5, currentIndex - 1.28 * sigma), 1);
            double p50 = Math.Round(currentIndex, 1);
            double p90 = Math.Round(Math.Min(1000, currentIndex + 1.28 * sigma), 1);

            result.Add(new ForecastPointDto
            {
                Year = forecastYear,
                IndexValue = p50,
                GdpBillionUsd = currentGdp,
                GrowthRatePct = Math.Round(projectedGrowth, 2),
                P10 = p10,
                P50 = p50,
                P90 = p90,
                ServiceImpactScore = Math.Round(currentImpact, 1),
                IsForecast = true
            });
        }

        return result;
    }

    private static string NormalizeScenario(string? scenario) =>
        (scenario ?? "baseline").Trim().ToLowerInvariant() switch
        {
            "optimistic" => "optimistic",
            "stress" => "stress",
            _ => "baseline"
        };

    private static string GetScenarioDescription(string scenario) => scenario switch
    {
        "optimistic" => "Kịch bản Tăng trưởng cao: Bứt phá AI, bán dẫn, chuyển đổi xanh và thương mại tự do thế hệ mới.",
        "stress" => "Kịch bản Biến động địa chính trị: Phân mảnh chuỗi cung ứng, biến động giá năng lượng và thắt chặt tài chính 2027-2029.",
        _ => "Kịch bản Cơ sở: Hội tụ tăng trưởng ổn định theo quỹ đạo Holt-Winters giảm chấn và chuyển dịch dịch vụ hóa."
    };
}
