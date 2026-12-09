using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

public sealed record MacroExportTableRequest(
    string Title,
    string? Subtitle,
    List<string> Columns,
    List<List<object?>> Rows,
    string? FileName = null);

public interface IMacroExportService
{
    Task<byte[]> ExportExcelAsync(CancellationToken ct = default);
    Task<byte[]> ExportPdfAsync(CancellationToken ct = default);
    Task<byte[]> ExportScenarioExcelAsync(MacroShockRequest? shock = null, CancellationToken ct = default);
    Task<byte[]> ExportExecutiveBriefPdfAsync(MacroShockRequest? shock = null, CancellationToken ct = default);
    byte[] ExportTableExcel(MacroExportTableRequest req);
    byte[] ExportTablePdf(MacroExportTableRequest req);
}

public sealed class MacroExportService(AppDbContext db, RealtimeFeedState? realtimeState = null) : IMacroExportService
{
    private const string TealHex = "#0F766E";
    private const string TealLightHex = "#F0FDFA";
    private const string BorderHex = "#CBD5E1";

    public async Task<byte[]> ExportExcelAsync(CancellationToken ct = default)
        => await ExportScenarioExcelAsync(null, ct);

    public async Task<byte[]> ExportScenarioExcelAsync(MacroShockRequest? shock = null, CancellationToken ct = default)
    {
        var data = await LoadSnapshotAsync(ct);
        var effectiveShock = shock ?? new MacroShockRequest
        {
            GeoCode = "VN",
            Year = 2026,
            UsdVndChangePct = 5.0,
            CnyVndChangePct = 3.0,
            FreightSpikePct = 30.0,
            TariffShockPct = 15.0,
            OilPriceChangePct = 8.0,
            InterestRateBps = 50
        };
        var simulator = new MacroScenarioSimulatorService(db);
        var simResult = await simulator.SimulateAsync(effectiveShock, ct);
        var watchlist = new MacroWatchlistService(db, realtimeState);
        var evalReport = await watchlist.EvaluateAllRulesAsync(ct);
        var monetary = new MonetaryYieldService(db);
        var yieldData = await monetary.GetYieldCurvesAsync(null, null, 1, 50, ct);
        var products = await db.EconomicProducts.AsNoTracking().OrderByDescending(p => p.Cagr2026To2036Pct).ToListAsync(ct);

        using var wb = new XLWorkbook();

        // Sheet 1: 9 Ngành kinh tế vĩ mô
        var wsSectors = wb.Worksheets.Add("9 Ngành Vĩ mô");
        WriteHeaderRow(wsSectors,
            new[] { "Mã ngành", "Tên ngành kinh tế", "Động lực Dịch vụ", "GDP Toàn cầu 2026 (Tỷ USD)", "Tăng trưởng 2026 (%)", "GDP Dự báo 2036 (Tỷ USD)", "Tăng trưởng 2036 (%)", "Mô tả phạm vi" },
            new double[] { 16, 28, 18, 24, 20, 24, 20, 52 });
        for (var i = 0; i < data.Sectors.Count; i++)
        {
            var s = data.Sectors[i];
            var row = i + 2;
            data.WorldSector2026.TryGetValue(s.Code, out var m26);
            data.WorldSector2036.TryGetValue(s.Code, out var m36);
            wsSectors.Cell(row, 1).Value = s.Code;
            wsSectors.Cell(row, 2).Value = s.Name;
            wsSectors.Cell(row, 3).Value = s.IsServiceDriver ? "Có" : "Ngành lõi";
            wsSectors.Cell(row, 4).Value = m26?.GdpBillionUsd ?? 0;
            wsSectors.Cell(row, 5).Value = m26?.GrowthRatePct ?? 0;
            wsSectors.Cell(row, 6).Value = m36?.GdpBillionUsd ?? 0;
            wsSectors.Cell(row, 7).Value = m36?.GrowthRatePct ?? 0;
            wsSectors.Cell(row, 8).Value = s.Description;
        }
        StyleDataRows(wsSectors, data.Sectors.Count, 8);

        // Sheet 2: 45 Tiểu ngành
        var wsSub = wb.Worksheets.Add("45 Tiểu ngành");
        WriteHeaderRow(wsSub,
            new[] { "Mã tiểu ngành", "Tên tiểu ngành", "Nhóm ngành", "Giai đoạn", "Thâm dụng vốn", "Nhạy cảm CS", "Rủi ro AI (%)", "Biên LN (%)", "Điểm đầu tư 2026", "Quỹ đạo toàn cầu", "Khuyến nghị" },
            new double[] { 24, 34, 16, 14, 16, 14, 14, 14, 18, 18, 22 });
        for (var i = 0; i < data.SubIndustries.Count; i++)
        {
            var sub = data.SubIndustries[i];
            var row = i + 2;
            data.SubMetrics2026.TryGetValue(sub.Code, out var sm);
            wsSub.Cell(row, 1).Value = sub.Code;
            wsSub.Cell(row, 2).Value = sub.Name;
            wsSub.Cell(row, 3).Value = sub.SectorCode;
            wsSub.Cell(row, 4).Value = sub.MaturityStage;
            wsSub.Cell(row, 5).Value = sub.CapitalIntensity;
            wsSub.Cell(row, 6).Value = sub.PolicySensitivity;
            wsSub.Cell(row, 7).Value = sub.AutomationRiskPct;
            wsSub.Cell(row, 8).Value = sub.AvgMarginPct;
            wsSub.Cell(row, 9).Value = sm?.InvestmentScore ?? 0;
            wsSub.Cell(row, 10).Value = sm?.GlobalTrajectoryScore ?? 0;
            wsSub.Cell(row, 11).Value = sm?.Recommendation ?? "THEO DÕI";
        }
        StyleDataRows(wsSub, data.SubIndustries.Count, 11);

        // Sheet 3: Dự báo dòng vốn & chuỗi chỉ số 2026–2036
        var wsForecast = wb.Worksheets.Add("Dự báo 2026-2036");
        WriteHeaderRow(wsForecast,
            new[] { "Năm", "Địa bàn", "Mã ngành", "Chỉ số Index", "Quy mô GDP (Tỷ USD)", "Tăng trưởng (%)", "P10 Thấp", "P90 Cao", "Loại dữ liệu" },
            new double[] { 10, 14, 16, 15, 22, 16, 14, 14, 18 });
        for (var i = 0; i < data.ForecastSeries.Count; i++)
        {
            var f = data.ForecastSeries[i];
            var row = i + 2;
            wsForecast.Cell(row, 1).Value = f.Year;
            wsForecast.Cell(row, 2).Value = f.GeoCode;
            wsForecast.Cell(row, 3).Value = f.SectorCode;
            wsForecast.Cell(row, 4).Value = Math.Round(f.IndexValue, 2);
            wsForecast.Cell(row, 5).Value = Math.Round(f.GdpBillionUsd, 2);
            wsForecast.Cell(row, 6).Value = Math.Round(f.GrowthRatePct, 2);
            wsForecast.Cell(row, 7).Value = Math.Round(f.ConfidenceLow, 2);
            wsForecast.Cell(row, 8).Value = Math.Round(f.ConfidenceHigh, 2);
            wsForecast.Cell(row, 9).Value = f.IsForecast ? "Dự báo" : "Hiện trạng";
        }
        StyleDataRows(wsForecast, data.ForecastSeries.Count, 9);

        // Sheet 4: Hành lang dòng vốn 2026–2036
        var wsFlows = wb.Worksheets.Add("Dòng vốn 2026-2036");
        WriteHeaderRow(wsFlows,
            new[] { "Năm", "Ngành", "Nguồn", "Đích", "Hướng luồng", "Cường độ", "Giá trị (Tỷ USD)", "Tăng trưởng (%)", "Diễn giải" },
            new double[] { 10, 16, 12, 12, 34, 12, 18, 16, 48 });
        for (var i = 0; i < data.FlowCorridors.Count; i++)
        {
            var e = data.FlowCorridors[i];
            var row = i + 2;
            wsFlows.Cell(row, 1).Value = e.Year;
            wsFlows.Cell(row, 2).Value = e.SectorCode;
            wsFlows.Cell(row, 3).Value = e.SourceGeoCode;
            wsFlows.Cell(row, 4).Value = e.TargetGeoCode;
            wsFlows.Cell(row, 5).Value = e.DirectionLabel;
            wsFlows.Cell(row, 6).Value = Math.Round(e.FlowIntensity, 1);
            wsFlows.Cell(row, 7).Value = Math.Round(e.VolumeBillionUsd, 2);
            wsFlows.Cell(row, 8).Value = Math.Round(e.GrowthRatePct, 2);
            wsFlows.Cell(row, 9).Value = e.Narrative;
        }
        StyleDataRows(wsFlows, data.FlowCorridors.Count, 9);

        // Sheet 5: 46 Quốc gia / Khu vực
        var wsGeo = wb.Worksheets.Add("46 Quốc gia & Khu vực");
        WriteHeaderRow(wsGeo,
            new[] { "Mã", "Tên Tiếng Việt", "Tên Tiếng Anh", "Cấp", "Thuộc vùng", "Tiền tệ", "Dân số", "Diện tích (km²)", "GDP 2026 (Tỷ USD)", "Tăng trưởng TB 2026 (%)", "Đặc trưng kinh tế" },
            new double[] { 14, 24, 24, 14, 14, 10, 16, 16, 20, 22, 48 });
        for (var i = 0; i < data.GeoItems.Count; i++)
        {
            var g = data.GeoItems[i];
            var row = i + 2;
            wsGeo.Cell(row, 1).Value = g.Node.Code;
            wsGeo.Cell(row, 2).Value = g.Node.Name;
            wsGeo.Cell(row, 3).Value = g.Node.NameEn;
            wsGeo.Cell(row, 4).Value = g.Node.Level == 0 ? "Khu vực" : g.Node.Level == -1 ? "Toàn cầu" : "Quốc gia";
            wsGeo.Cell(row, 5).Value = g.Node.ParentCode ?? "—";
            wsGeo.Cell(row, 6).Value = g.Node.CurrencyCode;
            wsGeo.Cell(row, 7).Value = g.Node.Population;
            wsGeo.Cell(row, 8).Value = Math.Round(g.Node.AreaKm2, 0);
            wsGeo.Cell(row, 9).Value = Math.Round(g.Gdp2026UsdBn, 2);
            wsGeo.Cell(row, 10).Value = Math.Round(g.AvgGrowth2026Pct, 2);
            wsGeo.Cell(row, 11).Value = g.Node.Summary;
        }
        StyleDataRows(wsGeo, data.GeoItems.Count, 11);

        // Sheet 6: Sản phẩm & Mã HS (Commodity / Value Chain Master)
        var wsProd = wb.Worksheets.Add("Sản phẩm & Mã HS");
        WriteHeaderRow(wsProd,
            new[] { "Mã SP", "Tên sản phẩm", "HS Code", "Ngành", "Quy mô ($B)", "Biên LN (%)", "CAGR 26-36 (%)", "Khuyến nghị", "Trung tâm XK", "Thị trường NK" },
            new double[] { 18, 34, 14, 16, 14, 14, 15, 22, 24, 24 });
        for (var i = 0; i < products.Count; i++)
        {
            var p = products[i];
            var row = i + 2;
            wsProd.Cell(row, 1).Value = p.Code;
            wsProd.Cell(row, 2).Value = p.NameVi;
            wsProd.Cell(row, 3).Value = string.IsNullOrWhiteSpace(p.HsCode) ? "Dịch vụ" : p.HsCode;
            wsProd.Cell(row, 4).Value = p.SectorCode;
            wsProd.Cell(row, 5).Value = Math.Round(p.MarketSizeUsdBn, 1);
            wsProd.Cell(row, 6).Value = Math.Round(p.GrossMarginPct, 1);
            wsProd.Cell(row, 7).Value = Math.Round(p.Cagr2026To2036Pct, 1);
            wsProd.Cell(row, 8).Value = p.InvestmentVerdict;
            wsProd.Cell(row, 9).Value = p.ExportHub;
            wsProd.Cell(row, 10).Value = p.ImportHub;
        }
        StyleDataRows(wsProd, products.Count, 10);

        // Sheet 7: Watchlist & Mô phỏng Sốc Vĩ mô
        var wsShock = wb.Worksheets.Add("Watchlist & Sốc Vĩ mô");
        WriteHeaderRow(wsShock,
            new[] { "Nhóm", "Mã / Ngành", "Chỉ tiêu / Quy tắc", "Giá trị Gốc / Ngưỡng", "Sau Sốc / Đo thực tế", "Chênh lệch / Trạng thái", "Kênh truyền dẫn / Khuyến nghị" },
            new double[] { 16, 18, 34, 18, 18, 22, 54 });
        var sr = 2;
        foreach (var sec in simResult.ImpactedSectors)
        {
            wsShock.Cell(sr, 1).Value = $"Sốc {simResult.GeoCode} ({simResult.Year})";
            wsShock.Cell(sr, 2).Value = sec.SectorCode;
            wsShock.Cell(sr, 3).Value = sec.SectorName;
            wsShock.Cell(sr, 4).Value = $"{sec.BaselineGrowthPct:F2}% ({sec.BaselineGdpUsdBn:N1}$B)";
            wsShock.Cell(sr, 5).Value = $"{sec.SimulatedGrowthPct:F2}% ({sec.SimulatedGdpUsdBn:N1}$B)";
            wsShock.Cell(sr, 6).Value = $"{sec.GrowthDeltaPct:+0.00;-0.00;0.00}đ% · {sec.ImpactVerdict}";
            wsShock.Cell(sr, 7).Value = sec.TransmissionChannel;
            sr++;
        }
        foreach (var ev in evalReport.Evaluations)
        {
            wsShock.Cell(sr, 1).Value = "Watchlist";
            wsShock.Cell(sr, 2).Value = ev.AssetOrMetricCode;
            wsShock.Cell(sr, 3).Value = ev.RuleName;
            wsShock.Cell(sr, 4).Value = $"{ev.Comparator} {ev.ThresholdValue:N2} {ev.Unit}";
            wsShock.Cell(sr, 5).Value = $"{ev.MeasuredValue:N2} {ev.Unit}";
            wsShock.Cell(sr, 6).Value = ev.Triggered ? $"VƯỢT NGƯỠNG ({ev.Severity})" : "Trong ngưỡng";
            wsShock.Cell(sr, 7).Value = ev.Message;
            sr++;
        }
        StyleDataRows(wsShock, Math.Max(0, sr - 2), 7);

        // Sheet 8: Lãi suất & Lợi suất Trái phiếu NHTW Đa khu vực
        var wsYield = wb.Worksheets.Add("Lãi suất & Lợi suất NHTW");
        WriteHeaderRow(wsYield,
            new[] { "Mã QG", "Quốc gia", "Ngân hàng Trung ương", "Lãi suất ĐH (%)", "Lạm phát (%)", "Real Rate (%)", "2Y (%)", "10Y (%)", "Spread 2s10s (bps)", "Lập trường" },
            new double[] { 12, 22, 30, 16, 15, 15, 12, 12, 18, 24 });
        for (var i = 0; i < yieldData.Items.Count; i++)
        {
            var y = yieldData.Items[i];
            var row = i + 2;
            wsYield.Cell(row, 1).Value = y.GeoCode;
            wsYield.Cell(row, 2).Value = y.GeoName;
            wsYield.Cell(row, 3).Value = y.CentralBank;
            wsYield.Cell(row, 4).Value = y.PolicyRatePct;
            wsYield.Cell(row, 5).Value = y.InflationPct;
            wsYield.Cell(row, 6).Value = y.RealPolicyRatePct;
            wsYield.Cell(row, 7).Value = y.Yield2Y;
            wsYield.Cell(row, 8).Value = y.Yield10Y;
            wsYield.Cell(row, 9).Value = y.Spread2Y10YBps;
            wsYield.Cell(row, 10).Value = y.PolicyStance;
        }
        StyleDataRows(wsYield, yieldData.Items.Count, 10);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportPdfAsync(CancellationToken ct = default)
        => await ExportExecutiveBriefPdfAsync(null, ct);

    public async Task<byte[]> ExportExecutiveBriefPdfAsync(MacroShockRequest? shock = null, CancellationToken ct = default)
    {
        var data = await LoadSnapshotAsync(ct);
        var effectiveShock = shock ?? new MacroShockRequest
        {
            GeoCode = "VN",
            Year = 2026,
            UsdVndChangePct = 5.0,
            CnyVndChangePct = 3.0,
            FreightSpikePct = 30.0,
            TariffShockPct = 15.0,
            OilPriceChangePct = 8.0,
            InterestRateBps = 50
        };
        var simulator = new MacroScenarioSimulatorService(db);
        var simResult = await simulator.SimulateAsync(effectiveShock, ct);
        var watchlist = new MacroWatchlistService(db, realtimeState);
        var evalReport = await watchlist.EvaluateAllRulesAsync(ct);
        var monetary = new MonetaryYieldService(db);
        var yieldData = await monetary.GetYieldCurvesAsync(null, null, 1, 50, ct);

        var countryCount = data.GeoItems.Count(x => x.Node.Level == 1);
        var regionCount = data.GeoItems.Count(x => x.Node.Level == 0);

        var topSubIndustries = data.SubIndustries
            .Select(s =>
            {
                data.SubMetrics2026.TryGetValue(s.Code, out var sm);
                return new
                {
                    Sub = s,
                    InvScore = sm?.InvestmentScore ?? 0,
                    GlobalScore = sm?.GlobalTrajectoryScore ?? 0,
                    Growth = sm?.GrowthRatePct ?? 0,
                    Rec = sm?.Recommendation ?? "THEO DÕI"
                };
            })
            .OrderByDescending(x => x.GlobalScore)
            .ThenByDescending(x => x.InvScore)
            .Take(16)
            .ToList();

        var topCountries = data.GeoItems
            .Where(x => x.Node.Level == 1)
            .OrderByDescending(x => x.Gdp2026UsdBn)
            .Take(16)
            .ToList();

        using var pdf = new PdfLayoutWriter(
            topLabel: "BÁO CÁO ĐIỀU HÀNH BẢN ĐỒ DÒNG VỐN VĨ MÔ",
            title: "BÁO CÁO BẢN ĐỒ DÒNG VỐN VĨ MÔ 10 NĂM 2026–2036 & TOP NGÀNH TĂNG TRƯỞNG",
            subtitle: $"MacroFlow Atlas · {data.Sectors.Count} Ngành vĩ mô · {data.SubIndustries.Count} Tiểu ngành · {countryCount} Quốc gia & {regionCount} Khu vực",
            metaRight:
            [
                $"UTC: {data.GeneratedAtUtc:dd/MM/yyyy HH:mm}",
                $"Sốc {simResult.GeoCode}: {simResult.ShockSeverityScore}/100"
            ],
            footerLeft: "MacroFlow Atlas · Bản đồ Dòng vốn Vĩ mô 2026–2036",
            landscape: false);

        pdf.AddKpiRow([
            ("Ngành vĩ mô", data.Sectors.Count.ToString(), "Chuỗi chỉ số 2026–2036", "teal"),
            ("Tiểu ngành", data.SubIndustries.Count.ToString(), "Chấm điểm 2 trục", "slate"),
            ("Quốc gia / KV", $"{countryCount} / {regionCount}", "Phạm vi toàn cầu", "ok"),
            ("Hành lang vốn", data.FlowCorridors.Count.ToString("N0"), "Giai đoạn 2026–2036", "warn")
        ]);

        // 1. 9 Ngành kinh tế vĩ mô (2026 -> 2036)
        pdf.AddSectionHeading("1. Tổng quan 9 Ngành Kinh tế Vĩ mô & Dự báo 2026–2036 (Toàn cầu)");
        pdf.AddTable(
            headers: ["Mã", "Tên ngành", "GDP 2026 ($B)", "TT 2026", "GDP 2036 ($B)", "TT 2036"],
            weights: [1.0f, 2.5f, 1.1f, 0.9f, 1.1f, 0.9f],
            rows: data.Sectors.Select(s =>
            {
                data.WorldSector2026.TryGetValue(s.Code, out var m26);
                data.WorldSector2036.TryGetValue(s.Code, out var m36);
                return (IReadOnlyList<string>)
                [
                    s.Code,
                    s.Name,
                    m26 != null ? m26.GdpBillionUsd.ToString("N1") : "—",
                    m26 != null ? $"{m26.GrowthRatePct:F1}%" : "—",
                    m36 != null ? m36.GdpBillionUsd.ToString("N1") : "—",
                    m36 != null ? $"{m36.GrowthRatePct:F1}%" : "—"
                ];
            }).ToList(),
            rightAlign: [false, false, true, true, true, true]);

        // 2. Top Tiểu ngành tăng trưởng
        pdf.AddSectionHeading("2. Top Tiểu ngành Tăng trưởng & Quỹ đạo Đầu tư (Top 16)");
        pdf.AddTable(
            headers: ["Tiểu ngành", "Ngành", "Tăng trưởng", "Đầu tư", "Toàn cầu", "Khuyến nghị"],
            weights: [2.5f, 1.0f, 0.9f, 0.8f, 0.8f, 1.4f],
            rows: topSubIndustries.Select(item => (IReadOnlyList<string>)
            [
                item.Sub.Name,
                item.Sub.SectorCode,
                $"{item.Growth:F1}%",
                $"{item.InvScore:F1}",
                $"{item.GlobalScore:F1}",
                item.Rec
            ]).ToList(),
            rightAlign: [false, false, true, true, true, false]);

        // 3. Top Hành lang dòng vốn 2026–2036
        pdf.AddSectionHeading("3. Top Hành lang Dòng vốn Vĩ mô 2026–2036 (Top 12 theo Quy mô)");
        pdf.AddTable(
            headers: ["Năm", "Ngành", "Tuyến / Hướng dòng vốn", "Quy mô ($B)", "Tăng trưởng"],
            weights: [0.6f, 1.0f, 2.6f, 1.0f, 0.9f],
            rows: data.FlowCorridors.Take(12).Select(f => (IReadOnlyList<string>)
            [
                f.Year.ToString(),
                f.SectorCode,
                string.IsNullOrWhiteSpace(f.DirectionLabel) ? $"{f.SourceGeoCode} -> {f.TargetGeoCode}" : f.DirectionLabel,
                f.VolumeBillionUsd.ToString("N1"),
                $"{f.GrowthRatePct:F1}%"
            ]).ToList(),
            rightAlign: [false, false, false, true, true]);

        // 4. Top Quốc gia trọng điểm
        pdf.AddSectionHeading("4. Top Quốc gia Trọng điểm theo Quy mô GDP 2026 (Top 16)");
        pdf.AddTable(
            headers: ["Mã", "Quốc gia", "Khu vực", "Tiền tệ", "GDP 2026 ($B)", "TT TB 2026"],
            weights: [0.6f, 2.0f, 1.0f, 0.8f, 1.1f, 0.9f],
            rows: topCountries.Select(g => (IReadOnlyList<string>)
            [
                g.Node.Code,
                g.Node.Name,
                g.Node.ParentCode ?? "—",
                g.Node.CurrencyCode,
                g.Gdp2026UsdBn.ToString("N1"),
                $"{g.AvgGrowth2026Pct:F2}%"
            ]).ToList(),
            rightAlign: [false, false, false, false, true, true]);

        // 5. Executive Macro Brief: Stress Test Sốc Vĩ mô & Cảnh báo Watchlist
        pdf.AddSectionHeading($"5. Executive Brief: Sốc Vĩ mô ({simResult.GeoCode} {simResult.Year} · Shock Index {simResult.ShockSeverityScore}/100)");
        pdf.AddBulletBox("Diễn giải tác động truyền dẫn", [simResult.SummaryNarrativeVi], "teal");
        pdf.AddTable(
            headers: ["Ngành bị tác động", "Gốc (%)", "Sau Sốc", "Chênh (%)", "GDP Sốc ($B)", "Đánh giá"],
            weights: [2.1f, 0.8f, 0.8f, 0.9f, 1.0f, 1.1f],
            rows: simResult.ImpactedSectors.Select(sec => (IReadOnlyList<string>)
            [
                sec.SectorName,
                $"{sec.BaselineGrowthPct:F2}%",
                $"{sec.SimulatedGrowthPct:F2}%",
                $"{sec.GrowthDeltaPct:+0.00;-0.00;0.00}%",
                $"{sec.SimulatedGdpUsdBn:N1}",
                sec.ImpactVerdict
            ]).ToList(),
            rightAlign: [false, true, true, true, true, false]);

        pdf.AddSectionHeading($"6. Watchlist Ngưỡng Tỷ giá, Hàng hóa & Cước Biển ({evalReport.TriggeredCount} đang kích hoạt)");
        pdf.AddTable(
            headers: ["Chỉ báo", "Quy tắc Watchlist", "Đo hiện tại", "Ngưỡng", "Tình trạng"],
            weights: [1.0f, 2.2f, 1.1f, 1.0f, 1.4f],
            rows: evalReport.Evaluations.Take(10).Select(ev => (IReadOnlyList<string>)
            [
                ev.AssetOrMetricCode,
                ev.RuleName,
                $"{ev.MeasuredValue:N2} {ev.Unit}",
                $"{ev.Comparator} {ev.ThresholdValue:N2}",
                ev.Triggered ? $"CẢNH BÁO ({ev.Severity})" : "Bình thường"
            ]).ToList(),
            rightAlign: [false, false, true, true, false]);

        // 7. Lãi suất NHTW & Đường cong Lợi suất Đa khu vực
        pdf.AddSectionHeading($"7. Lãi suất NHTW & Đường cong Lợi suất Đa khu vực (VN-US: {yieldData.VnUsPolicySpreadBps:+0.#;-0.#;0} bps)");
        pdf.AddTable(
            headers: ["QG", "Ngân hàng Trung ương", "Lãi suất", "2Y (%)", "10Y (%)", "2s10s (bps)", "Lập trường"],
            weights: [0.6f, 2.2f, 0.8f, 0.8f, 0.8f, 0.9f, 1.5f],
            rows: yieldData.Items.Select(y => (IReadOnlyList<string>)
            [
                y.GeoCode,
                y.CentralBank,
                $"{y.PolicyRatePct:F2}%",
                $"{y.Yield2Y:F2}%",
                $"{y.Yield10Y:F2}%",
                $"{y.Spread2Y10YBps:+0;-0;0}",
                y.PolicyStance
            ]).ToList(),
            rightAlign: [false, false, true, true, true, true, false]);

        return pdf.Build();
    }

    private async Task<MacroExportSnapshot> LoadSnapshotAsync(CancellationToken ct)
    {
        var sectors = await db.Sectors.AsNoTracking()
            .OrderBy(s => s.IsServiceDriver)
            .ThenBy(s => s.Code)
            .ToListAsync(ct);

        var subIndustries = await db.SubIndustries.AsNoTracking()
            .OrderBy(s => s.SectorCode)
            .ThenBy(s => s.Code)
            .ToListAsync(ct);

        var subMetricsRaw = await db.SubIndustryMetrics.AsNoTracking()
            .Where(m => m.Year == 2026 && (m.GeoCode == "WORLD" || m.GeoCode == "VN"))
            .ToListAsync(ct);

        var subMetrics2026 = subMetricsRaw
            .GroupBy(m => m.SubIndustryCode)
            .ToDictionary(
                g => g.Key,
                g => g.FirstOrDefault(x => x.GeoCode == "WORLD") ?? g.First(),
                StringComparer.OrdinalIgnoreCase);

        var forecastSeries = await db.SectorAnnualMetrics.AsNoTracking()
            .Where(m => m.Year >= 2026 && m.Year <= 2036 && (m.GeoCode == "WORLD" || m.GeoCode == "VN"))
            .OrderBy(m => m.GeoCode)
            .ThenBy(m => m.SectorCode)
            .ThenBy(m => m.Year)
            .ToListAsync(ct);

        var worldSector2026 = forecastSeries
            .Where(m => m.GeoCode == "WORLD" && m.Year == 2026)
            .GroupBy(m => m.SectorCode)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var worldSector2036 = forecastSeries
            .Where(m => m.GeoCode == "WORLD" && m.Year == 2036)
            .GroupBy(m => m.SectorCode)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var flowCorridors = await db.SectorFlowEdges.AsNoTracking()
            .Where(f => f.Year >= 2026 && f.Year <= 2036)
            .OrderByDescending(f => f.VolumeBillionUsd)
            .ThenByDescending(f => f.FlowIntensity)
            .Take(250)
            .ToListAsync(ct);

        var geoNodes = await db.GeoNodes.AsNoTracking()
            .Where(g => g.Level <= 1)
            .OrderBy(g => g.Level)
            .ThenByDescending(g => g.Population)
            .ToListAsync(ct);

        var raw2026Metrics = await db.SectorAnnualMetrics.AsNoTracking()
            .Where(m => m.Year == 2026)
            .Select(m => new { m.GeoCode, m.GdpBillionUsd, m.GrowthRatePct })
            .ToListAsync(ct);

        var metrics2026ByGeo = raw2026Metrics
            .GroupBy(m => m.GeoCode)
            .Select(g => new
            {
                GeoCode = g.Key,
                TotalGdp = g.Sum(x => x.GdpBillionUsd),
                AvgGrowth = g.Average(x => x.GrowthRatePct)
            })
            .ToDictionary(x => x.GeoCode, StringComparer.OrdinalIgnoreCase);

        var geoItems = geoNodes.Select(n =>
        {
            metrics2026ByGeo.TryGetValue(n.Code, out var stat);
            return new GeoExportRow(n, stat?.TotalGdp ?? 0, stat?.AvgGrowth ?? 0);
        }).ToList();

        return new MacroExportSnapshot(
            sectors,
            subIndustries,
            subMetrics2026,
            worldSector2026,
            worldSector2036,
            forecastSeries,
            flowCorridors,
            geoItems,
            DateTime.UtcNow);
    }

    private static void WriteHeaderRow(IXLWorksheet ws, string[] headers, double[] widths)
    {
        for (var i = 0; i < headers.Length; i++)
        {
            var col = i + 1;
            var cell = ws.Cell(1, col);
            cell.Value = headers[i];
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(TealHex);
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#0D9488");
            ws.Column(col).Width = widths[i];
        }
        ws.Row(1).Height = 24;
        ws.SheetView.FreezeRows(1);
    }

    private static void StyleDataRows(IXLWorksheet ws, int rowCount, int colCount)
    {
        for (var r = 2; r <= rowCount + 1; r++)
        {
            for (var c = 1; c <= colCount; c++)
            {
                var cell = ws.Cell(r, c);
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.FromHtml(BorderHex);
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                if (r % 2 == 1) cell.Style.Fill.BackgroundColor = XLColor.FromHtml(TealLightHex);
            }
        }
    }

    public byte[] ExportTableExcel(MacroExportTableRequest req)
    {
        var cols = req.Columns ?? [];
        var rows = req.Rows ?? [];
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("DuLieu_ManHinh");
        var widths = new double[cols.Count];
        for (var c = 0; c < cols.Count; c++)
        {
            var maxLen = cols[c].Length;
            for (var r = 0; r < Math.Min(rows.Count, 100); r++)
            {
                if (c < rows[r].Count)
                    maxLen = Math.Max(maxLen, FormatTableCell(rows[r][c]).Length);
            }
            widths[c] = Math.Clamp(maxLen + 5, 13, 50);
        }
        WriteHeaderRow(ws, cols.ToArray(), widths);
        for (var r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            for (var c = 0; c < cols.Count; c++)
            {
                var raw = c < row.Count ? row[c] : null;
                var cell = ws.Cell(r + 2, c + 1);
                if (raw is JsonElement je && je.ValueKind == JsonValueKind.Number && je.TryGetDecimal(out var dec))
                {
                    cell.Value = dec;
                    cell.Style.NumberFormat.Format = "#,##0.##";
                }
                else if (raw is decimal d)
                {
                    cell.Value = d;
                    cell.Style.NumberFormat.Format = "#,##0.##";
                }
                else if (raw is double dv)
                {
                    cell.Value = dv;
                    cell.Style.NumberFormat.Format = "#,##0.##";
                }
                else if (raw is int iv)
                {
                    cell.Value = iv;
                    cell.Style.NumberFormat.Format = "#,##0";
                }
                else if (raw is long lv)
                {
                    cell.Value = lv;
                    cell.Style.NumberFormat.Format = "#,##0";
                }
                else
                {
                    cell.Value = FormatTableCell(raw);
                }
            }
        }
        StyleDataRows(ws, rows.Count, cols.Count);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExportTablePdf(MacroExportTableRequest req)
    {
        var headers = req.Columns ?? [];
        var rows = (req.Rows ?? [])
            .Select(r => (IReadOnlyList<string>)Enumerable.Range(0, headers.Count)
                .Select(i => i < r.Count ? FormatTableCell(r[i]) : "")
                .ToList())
            .ToList();

        var weights = new float[headers.Count];
        for (var c = 0; c < headers.Count; c++)
        {
            var maxLen = headers[c].Length;
            for (var r = 0; r < Math.Min(rows.Count, 40); r++)
                maxLen = Math.Max(maxLen, rows[r][c].Length);
            weights[c] = Math.Clamp(maxLen / 6f, 0.7f, 2.8f);
        }

        var viCulture = CultureInfo.GetCultureInfo("vi-VN");
        var upperTitle = (string.IsNullOrWhiteSpace(req.Title) ? "BÁO CÁO MACROFLOW ATLAS" : req.Title).ToUpper(viCulture);
        using var pdf = new PdfLayoutWriter(
            topLabel: "MACROFLOW ATLAS · BÁO CÁO PHÂN TÍCH VĨ MÔ",
            title: upperTitle,
            subtitle: string.IsNullOrWhiteSpace(req.Subtitle) ? $"Tổng số bản ghi: {rows.Count}" : req.Subtitle,
            metaRight: [$"Số bản ghi: {rows.Count}", $"UTC: {DateTime.UtcNow:dd/MM/yyyy HH:mm}"],
            footerLeft: $"MacroFlow Atlas — {req.Title}",
            landscape: headers.Count >= 6);

        pdf.AddTable(headers, weights, rows);
        return pdf.Build();
    }

    private static string FormatTableCell(object? raw)
    {
        if (raw is null) return "";
        var viCulture = CultureInfo.GetCultureInfo("vi-VN");
        if (raw is JsonElement je)
        {
            return je.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => "",
                JsonValueKind.String => je.GetString() ?? "",
                JsonValueKind.Number => je.TryGetInt64(out var l)
                    ? l.ToString("#,##0", viCulture)
                    : je.TryGetDecimal(out var dec) ? dec.ToString("#,##0.##", viCulture) : je.ToString(),
                JsonValueKind.True => "Có",
                JsonValueKind.False => "Không",
                _ => je.ToString()
            };
        }
        return Convert.ToString(raw, viCulture) ?? "";
    }

    private sealed record GeoExportRow(GeoNode Node, double Gdp2026UsdBn, double AvgGrowth2026Pct);

    private sealed record MacroExportSnapshot(
        List<Sector> Sectors,
        List<SubIndustry> SubIndustries,
        Dictionary<string, SubIndustryMetric> SubMetrics2026,
        Dictionary<string, SectorAnnualMetric> WorldSector2026,
        Dictionary<string, SectorAnnualMetric> WorldSector2036,
        List<SectorAnnualMetric> ForecastSeries,
        List<SectorFlowEdge> FlowCorridors,
        List<GeoExportRow> GeoItems,
        DateTime GeneratedAtUtc);
}
