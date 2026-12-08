using ClosedXML.Excel;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MacroFlowAtlas.Services;

public interface IMacroExportService
{
    Task<byte[]> ExportExcelAsync(CancellationToken ct = default);
    Task<byte[]> ExportPdfAsync(CancellationToken ct = default);
    Task<byte[]> ExportScenarioExcelAsync(MacroShockRequest? shock = null, CancellationToken ct = default);
    Task<byte[]> ExportExecutiveBriefPdfAsync(MacroShockRequest? shock = null, CancellationToken ct = default);
}

public sealed class MacroExportService(AppDbContext db, RealtimeFeedState? realtimeState = null) : IMacroExportService
{
    private static readonly string PdfFont = OperatingSystem.IsLinux() ? "DejaVu Sans" : "Arial";
    private const string TealHex = "#0F766E";
    private const string TealLightHex = "#F0FDFA";
    private const string BorderHex = "#CBD5E1";

    static MacroExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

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

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(9).FontColor("#0F172A"));

                page.Header().Background(TealHex).Padding(12).Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        left.Item().Text("BÁO CÁO BẢN ĐỒ DÒNG VỐN VĨ MÔ 10 NĂM 2026–2036 & TOP NGÀNH TĂNG TRƯỞNG")
                            .FontSize(12.5f).Bold().FontColor(Colors.White);
                        left.Item().PaddingTop(2)
                            .Text($"MacroFlow Atlas · {data.Sectors.Count} Ngành vĩ mô · {data.SubIndustries.Count} Tiểu ngành · {countryCount} Quốc gia & {regionCount} Khu vực")
                            .FontSize(8.5f).FontColor("#CCFBF1");
                    });
                    row.ConstantItem(120).AlignRight().AlignMiddle().Column(right =>
                    {
                        right.Item().AlignRight().Text("Ngày xuất (UTC)").FontSize(7.5f).FontColor("#CCFBF1");
                        right.Item().AlignRight().Text(data.GeneratedAtUtc.ToString("dd/MM/yyyy HH:mm"))
                            .FontSize(9).Bold().FontColor(Colors.White);
                    });
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Row(row =>
                    {
                        row.Spacing(8);
                        KpiCard(row.RelativeItem(), "Ngành vĩ mô", data.Sectors.Count.ToString(), "Chuỗi chỉ số 2026–2036");
                        KpiCard(row.RelativeItem(), "Tiểu ngành", data.SubIndustries.Count.ToString(), "Chấm điểm 2 trục");
                        KpiCard(row.RelativeItem(), "Quốc gia / KV", $"{countryCount} / {regionCount}", "Phạm vi toàn cầu");
                        KpiCard(row.RelativeItem(), "Hành lang vốn", data.FlowCorridors.Count.ToString("N0"), "Giai đoạn 2026–2036");
                    });

                    // 1. 9 Ngành kinh tế vĩ mô (2026 -> 2036)
                    col.Item().Text("1. Tổng quan 9 Ngành Kinh tế Vĩ mô & Dự báo 2026–2036 (Toàn cầu)").FontSize(11).Bold().FontColor(TealHex);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(72);
                            c.RelativeColumn(2.1f);
                            c.ConstantColumn(74);
                            c.ConstantColumn(60);
                            c.ConstantColumn(74);
                            c.ConstantColumn(60);
                        });
                        PdfTableHeader(table, new[] { "Mã", "Tên ngành", "GDP 2026 ($B)", "TT 2026", "GDP 2036 ($B)", "TT 2036" });
                        foreach (var s in data.Sectors)
                        {
                            data.WorldSector2026.TryGetValue(s.Code, out var m26);
                            data.WorldSector2036.TryGetValue(s.Code, out var m36);
                            PdfCell(table, s.Code);
                            PdfCell(table, s.Name);
                            PdfCell(table, m26 != null ? m26.GdpBillionUsd.ToString("N1") : "—");
                            PdfCell(table, m26 != null ? $"{m26.GrowthRatePct:F1}%" : "—");
                            PdfCell(table, m36 != null ? m36.GdpBillionUsd.ToString("N1") : "—");
                            PdfCell(table, m36 != null ? $"{m36.GrowthRatePct:F1}%" : "—");
                        }
                    });

                    // 2. Top Tiểu ngành tăng trưởng
                    col.Item().Text("2. Top Tiểu ngành Tăng trưởng & Quỹ đạo Đầu tư (Top 16)").FontSize(11).Bold().FontColor(TealHex);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(2.5f);
                            c.ConstantColumn(70);
                            c.ConstantColumn(55);
                            c.ConstantColumn(58);
                            c.ConstantColumn(58);
                            c.RelativeColumn(1.4f);
                        });
                        PdfTableHeader(table, new[] { "Tiểu ngành", "Ngành", "Tăng trưởng", "Đầu tư", "Toàn cầu", "Khuyến nghị" });
                        foreach (var item in topSubIndustries)
                        {
                            PdfCell(table, item.Sub.Name);
                            PdfCell(table, item.Sub.SectorCode);
                            PdfCell(table, $"{item.Growth:F1}%");
                            PdfCell(table, $"{item.InvScore:F1}");
                            PdfCell(table, $"{item.GlobalScore:F1}");
                            PdfCell(table, item.Rec);
                        }
                    });

                    // 3. Top Hành lang dòng vốn 2026–2036
                    col.Item().Text("3. Top Hành lang Dòng vốn Vĩ mô 2026–2036 (Top 12 theo Quy mô)").FontSize(11).Bold().FontColor(TealHex);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(36);
                            c.ConstantColumn(68);
                            c.RelativeColumn(2.4f);
                            c.ConstantColumn(68);
                            c.ConstantColumn(58);
                        });
                        PdfTableHeader(table, new[] { "Năm", "Ngành", "Tuyến / Hướng dòng vốn", "Quy mô ($B)", "Tăng trưởng" });
                        foreach (var f in data.FlowCorridors.Take(12))
                        {
                            PdfCell(table, f.Year.ToString());
                            PdfCell(table, f.SectorCode);
                            PdfCell(table, string.IsNullOrWhiteSpace(f.DirectionLabel) ? $"{f.SourceGeoCode} -> {f.TargetGeoCode}" : f.DirectionLabel);
                            PdfCell(table, f.VolumeBillionUsd.ToString("N1"));
                            PdfCell(table, $"{f.GrowthRatePct:F1}%");
                        }
                    });

                    // 4. Top Quốc gia trọng điểm
                    col.Item().Text("4. Top Quốc gia Trọng điểm theo Quy mô GDP 2026 (Top 16)").FontSize(11).Bold().FontColor(TealHex);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(44);
                            c.RelativeColumn(1.9f);
                            c.ConstantColumn(75);
                            c.ConstantColumn(55);
                            c.ConstantColumn(75);
                            c.ConstantColumn(68);
                        });
                        PdfTableHeader(table, new[] { "Mã", "Quốc gia", "Khu vực", "Tiền tệ", "GDP 2026 ($B)", "TT TB 2026" });
                        foreach (var g in topCountries)
                        {
                            PdfCell(table, g.Node.Code);
                            PdfCell(table, g.Node.Name);
                            PdfCell(table, g.Node.ParentCode ?? "—");
                            PdfCell(table, g.Node.CurrencyCode);
                            PdfCell(table, g.Gdp2026UsdBn.ToString("N1"));
                            PdfCell(table, $"{g.AvgGrowth2026Pct:F2}%");
                        }
                    });

                    // 5. Executive Macro Brief: Stress Test Sốc Vĩ mô & Cảnh báo Watchlist
                    col.Item().Text($"5. Executive Brief: Sốc Vĩ mô ({simResult.GeoCode} {simResult.Year} · Shock Index {simResult.ShockSeverityScore}/100)")
                        .FontSize(11).Bold().FontColor(TealHex);
                    col.Item().Border(0.75f).BorderColor(BorderHex).Background(TealLightHex).Padding(7)
                        .Text(simResult.SummaryNarrativeVi).FontSize(8.2f);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(2.1f);
                            c.ConstantColumn(58);
                            c.ConstantColumn(58);
                            c.ConstantColumn(60);
                            c.ConstantColumn(68);
                            c.ConstantColumn(72);
                        });
                        PdfTableHeader(table, new[] { "Ngành bị tác động", "Gốc (%)", "Sau Sốc", "Chênh (%)", "GDP Sốc ($B)", "Đánh giá" });
                        foreach (var sec in simResult.ImpactedSectors)
                        {
                            PdfCell(table, sec.SectorName);
                            PdfCell(table, $"{sec.BaselineGrowthPct:F2}%");
                            PdfCell(table, $"{sec.SimulatedGrowthPct:F2}%");
                            PdfCell(table, $"{sec.GrowthDeltaPct:+0.00;-0.00;0.00}%");
                            PdfCell(table, $"{sec.SimulatedGdpUsdBn:N1}");
                            PdfCell(table, sec.ImpactVerdict);
                        }
                    });

                    col.Item().Text($"6. Watchlist Ngưỡng Tỷ giá, Hàng hóa & Cước Biển ({evalReport.TriggeredCount} đang kích hoạt)")
                        .FontSize(11).Bold().FontColor(TealHex);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(80);
                            c.RelativeColumn(2f);
                            c.ConstantColumn(82);
                            c.ConstantColumn(82);
                            c.RelativeColumn(1.4f);
                        });
                        PdfTableHeader(table, new[] { "Chỉ báo", "Quy tắc Watchlist", "Đo hiện tại", "Ngưỡng", "Tình trạng" });
                        foreach (var ev in evalReport.Evaluations.Take(10))
                        {
                            PdfCell(table, ev.AssetOrMetricCode);
                            PdfCell(table, ev.RuleName);
                            PdfCell(table, $"{ev.MeasuredValue:N2} {ev.Unit}");
                            PdfCell(table, $"{ev.Comparator} {ev.ThresholdValue:N2}");
                            PdfCell(table, ev.Triggered ? $"CẢNH BÁO ({ev.Severity})" : "Bình thường");
                        }
                    });
                });

                page.Footer().AlignCenter().Text(txt =>
                {
                    txt.Span("MacroFlow Atlas · Bản đồ Dòng vốn Vĩ mô 2026–2036 · Trang ").FontSize(8).FontColor("#64748B");
                    txt.CurrentPageNumber().FontSize(8).FontColor("#64748B");
                    txt.Span(" / ").FontSize(8).FontColor("#64748B");
                    txt.TotalPages().FontSize(8).FontColor("#64748B");
                });
            });
        });

        return doc.GeneratePdf();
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

    private static void KpiCard(IContainer container, string label, string value, string sub)
    {
        container.Border(0.75f).BorderColor(BorderHex).Background("#F8FAFC").Padding(8).Column(c =>
        {
            c.Item().Text(label).FontSize(7.5f).FontColor("#64748B");
            c.Item().PaddingTop(2).Text(value).FontSize(13).Bold().FontColor(TealHex);
            c.Item().PaddingTop(1).Text(sub).FontSize(7).FontColor("#475569");
        });
    }

    private static void PdfTableHeader(TableDescriptor table, string[] headers)
    {
        table.Header(header =>
        {
            foreach (var h in headers)
            {
                header.Cell().Background(TealHex).Padding(5)
                    .Text(h).FontSize(8.2f).Bold().FontColor(Colors.White);
            }
        });
    }

    private static void PdfCell(TableDescriptor table, string text)
    {
        table.Cell().BorderBottom(0.5f).BorderColor(BorderHex).Padding(4)
            .Text(text).FontSize(8f);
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
