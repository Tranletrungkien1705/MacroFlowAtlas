using System.Data;
using System.Data.Common;
using ClosedXML.Excel;
using MacroFlowAtlas.Data;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

public sealed record RegionYieldCurveDto(
    string GeoCode,
    string GeoName,
    string CentralBank,
    double PolicyRatePct,
    double InflationPct,
    double RealPolicyRatePct,
    double Yield3M,
    double Yield1Y,
    double Yield2Y,
    double Yield5Y,
    double Yield10Y,
    double Yield30Y,
    double Spread2Y10YBps,
    bool IsInverted,
    string PolicyStance,
    string FxSensitivityNote,
    string NextMeetingLabel,
    DateTimeOffset UpdatedAtUtc);

public sealed record YieldCurveTrackerResponseDto(
    DateTimeOffset GeneratedAtUtc,
    int TotalRegions,
    int InvertedCount,
    double Us2s10sSpreadBps,
    double VnUsPolicySpreadBps,
    List<RegionYieldCurveDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);

public sealed record YieldShiftSimulationRequest(
    double FedShiftBps = 50,
    double SbvShiftBps = 25,
    double InflationSurprisePct = 0.4,
    string TargetGeoCode = "VN");

public sealed record YieldShiftSimulationResultDto(
    DateTimeOffset SimulatedAtUtc,
    double FedShiftBps,
    double SbvShiftBps,
    double InflationSurprisePct,
    string TargetGeoCode,
    double Us10YProjectedPct,
    double Vn10YProjectedPct,
    double VnUsCarrySpreadBps,
    double EstimatedUsdVndPressurePct,
    double EstimatedWorkingCapitalRatePct,
    string NarrativeVi,
    List<RegionYieldCurveDto> SimulatedCurves);

/// <summary>
/// Dịch vụ theo dõi Đường cong Lợi suất Trái phiếu Chính phủ &amp; Chính sách Lãi suất NHTW Đa khu vực (Fed, ECB, PBOC, BOJ, SBV, BOE, RBI, ASEAN),
/// lưu trữ &amp; khởi tạo lược đồ bằng ADO.NET DbCommand thuần tương thích cả Neon PostgreSQL lẫn SQLite.
/// </summary>
public sealed class MonetaryYieldService(AppDbContext db)
{
    private static readonly RegionYieldCurveDto[] SeedRows =
    [
        new("US", "Hoa Kỳ", "Federal Reserve (Fed)", 4.25, 2.70, 1.55, 4.28, 4.16, 4.02, 4.09, 4.26, 4.52, 24.0, false, "Gradual Easing", "USD dẫn hướng dòng vốn toàn cầu; lợi suất 10Y chi phối định giá Tech & FX EM.", "FOMC Q2/2026", DateTimeOffset.UtcNow),
        new("VN", "Việt Nam", "Ngân hàng Nhà nước (SBV)", 4.50, 3.45, 1.05, 3.85, 4.10, 4.35, 4.65, 5.05, 5.45, 70.0, false, "Growth Accommodative", "Ưu tiên mặt bằng lãi suất hỗ trợ tín dụng sản xuất và xuất khẩu, giữ ổn định USD/VND.", "Điều hành Tín dụng Quý", DateTimeOffset.UtcNow),
        new("EU", "Khu vực Eurozone", "European Central Bank (ECB)", 2.75, 2.20, 0.55, 2.72, 2.58, 2.48, 2.55, 2.78, 3.05, 30.0, false, "Gradual Easing", "EUR nhạy với chênh lệch lợi suất Bund–Treasury và chi phí năng lượng.", "Governing Council", DateTimeOffset.UtcNow),
        new("CN", "Trung Quốc", "People's Bank of China (PBOC)", 1.50, 0.70, 0.80, 1.38, 1.46, 1.54, 1.72, 1.98, 2.25, 44.0, false, "Stimulus Easing", "Lãi suất LPR thấp kích cầu nội địa & xuất khẩu công nghiệp, tạo áp lực tỷ giá CNY.", "PBOC Monthly LPR", DateTimeOffset.UtcNow),
        new("JP", "Nhật Bản", "Bank of Japan (BOJ)", 0.50, 2.60, -2.10, 0.35, 0.58, 0.78, 1.02, 1.38, 2.15, 60.0, false, "Normalizing Hike", "Đảo chiều carry-trade Yên khi JGB 10Y vượt 1.3%, tác động vốn FDI vào ASEAN.", "BOJ MPM", DateTimeOffset.UtcNow),
        new("GB", "Vương quốc Anh", "Bank of England (BOE)", 4.50, 2.95, 1.55, 4.48, 4.32, 4.24, 4.34, 4.56, 4.92, 32.0, false, "Hawkish Hold", "Lạm phát dịch vụ dai dẳng giữ Gilt dài hạn ở vùng cao.", "BOE MPC", DateTimeOffset.UtcNow),
        new("IN", "Ấn Độ", "Reserve Bank of India (RBI)", 6.25, 4.50, 1.75, 6.32, 6.40, 6.45, 6.62, 6.84, 7.08, 39.0, false, "Hawkish Hold", "Thu hút dòng vốn trái phiếu toàn cầu nhờ real rate dương và tăng trưởng GDP >6.5%.", "RBI MPC", DateTimeOffset.UtcNow),
        new("SG", "Singapore", "Monetary Authority (MAS)", 3.15, 2.10, 1.05, 3.08, 2.96, 2.86, 2.92, 3.04, 3.18, 18.0, false, "Neutral S$NEER", "MAS điều hành biên độ tỷ giá rổ tiền tệ S$NEER làm van giữ ổn định tài chính ASEAN.", "MAS Semi-Annual", DateTimeOffset.UtcNow),
        new("ID", "Indonesia", "Bank Indonesia (BI)", 5.75, 2.80, 2.95, 5.95, 6.18, 6.42, 6.70, 6.95, 7.12, 53.0, false, "FX Stability Hold", "Lãi suất thực cao bảo vệ tỷ giá IDR và thu hút vốn hạ tầng khoáng sản.", "BI RDG", DateTimeOffset.UtcNow),
        new("TH", "Thái Lan", "Bank of Thailand (BOT)", 2.00, 1.25, 0.75, 1.98, 2.04, 2.12, 2.28, 2.48, 2.82, 36.0, false, "Growth Accommodative", "Duy trì lãi suất thấp hỗ trợ phục hồi du lịch, tiêu dùng và xuất khẩu nông sản.", "BOT MPC", DateTimeOffset.UtcNow)
    ];

    public async Task EnsureSeededAsync(CancellationToken ct = default)
    {
        var conn = db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            var isPostgres = db.Database.IsNpgsql();
            var ddl = isPostgres
                ? """
                  CREATE TABLE IF NOT EXISTS "MacroYieldCurves" (
                      "GeoCode" VARCHAR(16) PRIMARY KEY,
                      "GeoName" VARCHAR(120) NOT NULL,
                      "CentralBank" VARCHAR(140) NOT NULL,
                      "PolicyRatePct" DOUBLE PRECISION NOT NULL,
                      "InflationPct" DOUBLE PRECISION NOT NULL,
                      "RealPolicyRatePct" DOUBLE PRECISION NOT NULL,
                      "Yield3M" DOUBLE PRECISION NOT NULL,
                      "Yield1Y" DOUBLE PRECISION NOT NULL,
                      "Yield2Y" DOUBLE PRECISION NOT NULL,
                      "Yield5Y" DOUBLE PRECISION NOT NULL,
                      "Yield10Y" DOUBLE PRECISION NOT NULL,
                      "Yield30Y" DOUBLE PRECISION NOT NULL,
                      "Spread2Y10YBps" DOUBLE PRECISION NOT NULL,
                      "IsInverted" BOOLEAN NOT NULL,
                      "PolicyStance" VARCHAR(64) NOT NULL,
                      "FxSensitivityNote" VARCHAR(400) NOT NULL,
                      "NextMeetingLabel" VARCHAR(64) NOT NULL,
                      "UpdatedAtUtc" VARCHAR(64) NOT NULL
                  );
                  """
                : """
                  CREATE TABLE IF NOT EXISTS "MacroYieldCurves" (
                      "GeoCode" TEXT PRIMARY KEY,
                      "GeoName" TEXT NOT NULL,
                      "CentralBank" TEXT NOT NULL,
                      "PolicyRatePct" REAL NOT NULL,
                      "InflationPct" REAL NOT NULL,
                      "RealPolicyRatePct" REAL NOT NULL,
                      "Yield3M" REAL NOT NULL,
                      "Yield1Y" REAL NOT NULL,
                      "Yield2Y" REAL NOT NULL,
                      "Yield5Y" REAL NOT NULL,
                      "Yield10Y" REAL NOT NULL,
                      "Yield30Y" REAL NOT NULL,
                      "Spread2Y10YBps" REAL NOT NULL,
                      "IsInverted" INTEGER NOT NULL,
                      "PolicyStance" TEXT NOT NULL,
                      "FxSensitivityNote" TEXT NOT NULL,
                      "NextMeetingLabel" TEXT NOT NULL,
                      "UpdatedAtUtc" TEXT NOT NULL
                  );
                  """;

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = ddl;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            long count;
            await using (var countCmd = conn.CreateCommand())
            {
                countCmd.CommandText = "SELECT COUNT(*) FROM \"MacroYieldCurves\";";
                count = Convert.ToInt64(await countCmd.ExecuteScalarAsync(ct));
            }

            if (count == 0)
            {
                foreach (var row in SeedRows)
                {
                    await UpsertRowAsync(conn, isPostgres, row, ct);
                }
            }
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
                await conn.CloseAsync();
        }
    }

    public async Task<YieldCurveTrackerResponseDto> GetYieldCurvesAsync(
        string? q = null,
        string? stance = null,
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default)
    {
        await EnsureSeededAsync(ct);

        var safeSize = pageSize is 15 or 25 or 50 ? pageSize : 15;
        var safePage = Math.Max(1, page);

        var conn = db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        var all = new List<RegionYieldCurveDto>();
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT "GeoCode", "GeoName", "CentralBank", "PolicyRatePct", "InflationPct", "RealPolicyRatePct",
                       "Yield3M", "Yield1Y", "Yield2Y", "Yield5Y", "Yield10Y", "Yield30Y",
                       "Spread2Y10YBps", "IsInverted", "PolicyStance", "FxSensitivityNote", "NextMeetingLabel", "UpdatedAtUtc"
                FROM "MacroYieldCurves"
                ORDER BY "GeoCode";
                """;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                all.Add(ReadRow(reader));
            }
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
                await conn.CloseAsync();
        }

        IEnumerable<RegionYieldCurveDto> filtered = all;
        if (!string.IsNullOrWhiteSpace(stance) && !string.Equals(stance.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var s = stance.Trim();
            filtered = filtered.Where(x => x.PolicyStance.Contains(s, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            filtered = filtered.Where(x =>
                x.GeoCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.GeoName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.CentralBank.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var list = filtered.ToList();
        var totalCount = list.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)safeSize));
        var paged = list.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();

        var us = all.FirstOrDefault(x => x.GeoCode == "US");
        var vn = all.FirstOrDefault(x => x.GeoCode == "VN");

        return new YieldCurveTrackerResponseDto(
            GeneratedAtUtc: DateTimeOffset.UtcNow,
            TotalRegions: all.Count,
            InvertedCount: all.Count(x => x.IsInverted),
            Us2s10sSpreadBps: us?.Spread2Y10YBps ?? 0,
            VnUsPolicySpreadBps: Math.Round(((vn?.PolicyRatePct ?? 4.5) - (us?.PolicyRatePct ?? 4.25)) * 100.0, 1),
            Items: paged,
            TotalCount: totalCount,
            Page: Math.Min(safePage, totalPages),
            PageSize: safeSize,
            TotalPages: totalPages);
    }

    public async Task<YieldShiftSimulationResultDto> SimulateYieldShiftAsync(
        YieldShiftSimulationRequest request,
        CancellationToken ct = default)
    {
        var tracker = await GetYieldCurvesAsync(null, null, 1, 50, ct);
        var fedDeltaPct = request.FedShiftBps / 100.0;
        var sbvDeltaPct = request.SbvShiftBps / 100.0;
        var infShift = request.InflationSurprisePct;

        var simulated = tracker.Items.Select(item =>
        {
            double policyDelta = item.GeoCode switch
            {
                "US" => fedDeltaPct,
                "VN" => sbvDeltaPct,
                "SG" or "ID" or "TH" => (fedDeltaPct * 0.45) + (sbvDeltaPct * 0.25),
                "EU" or "GB" => fedDeltaPct * 0.55,
                "CN" => fedDeltaPct * 0.15,
                _ => fedDeltaPct * 0.35
            };

            var longShift = (policyDelta * 0.65) + (infShift * 0.50);
            var y3M = Math.Round(Math.Max(0.05, item.Yield3M + policyDelta * 0.95), 2);
            var y1Y = Math.Round(Math.Max(0.10, item.Yield1Y + policyDelta * 0.85 + infShift * 0.20), 2);
            var y2Y = Math.Round(Math.Max(0.15, item.Yield2Y + policyDelta * 0.78 + infShift * 0.32), 2);
            var y5Y = Math.Round(Math.Max(0.20, item.Yield5Y + longShift * 0.90), 2);
            var y10Y = Math.Round(Math.Max(0.25, item.Yield10Y + longShift), 2);
            var y30Y = Math.Round(Math.Max(0.30, item.Yield30Y + longShift * 1.05), 2);
            var newPolicy = Math.Round(Math.Max(0.0, item.PolicyRatePct + policyDelta), 2);
            var newInf = Math.Round(Math.Max(0.0, item.InflationPct + infShift), 2);
            var spread = Math.Round((y10Y - y2Y) * 100.0, 1);

            return item with
            {
                PolicyRatePct = newPolicy,
                InflationPct = newInf,
                RealPolicyRatePct = Math.Round(newPolicy - newInf, 2),
                Yield3M = y3M,
                Yield1Y = y1Y,
                Yield2Y = y2Y,
                Yield5Y = y5Y,
                Yield10Y = y10Y,
                Yield30Y = y30Y,
                Spread2Y10YBps = spread,
                IsInverted = spread < 0
            };
        }).ToList();

        var usSim = simulated.FirstOrDefault(x => x.GeoCode == "US");
        var vnSim = simulated.FirstOrDefault(x => x.GeoCode == "VN");
        var carryBps = Math.Round(((vnSim?.PolicyRatePct ?? 4.5) - (usSim?.PolicyRatePct ?? 4.25)) * 100.0, 1);
        var usdVndPressure = Math.Round(((request.FedShiftBps - request.SbvShiftBps) / 100.0) * 1.45 + infShift * 0.65, 2);
        var workingCapRate = Math.Round((vnSim?.PolicyRatePct ?? 4.5) + 3.2, 2);

        var narrative = carryBps < 0
            ? $"Cảnh báo carry spread VN-US âm ({carryBps:F0} bps): áp lực tỷ giá USD/VND +{usdVndPressure:F2}% và chi phí vốn lưu động nhập khẩu ước tính {workingCapRate:F2}%."
            : $"Chênh lệch lãi suất VN-US duy trì +{carryBps:F0} bps: áp lực tỷ giá USD/VND kiểm soát ở mức {usdVndPressure:+0.00;-0.00;0.00}%, lãi suất vay ngắn hạn quanh {workingCapRate:F2}%.";

        return new YieldShiftSimulationResultDto(
            SimulatedAtUtc: DateTimeOffset.UtcNow,
            FedShiftBps: request.FedShiftBps,
            SbvShiftBps: request.SbvShiftBps,
            InflationSurprisePct: request.InflationSurprisePct,
            TargetGeoCode: request.TargetGeoCode,
            Us10YProjectedPct: usSim?.Yield10Y ?? 4.26,
            Vn10YProjectedPct: vnSim?.Yield10Y ?? 5.05,
            VnUsCarrySpreadBps: carryBps,
            EstimatedUsdVndPressurePct: usdVndPressure,
            EstimatedWorkingCapitalRatePct: workingCapRate,
            NarrativeVi: narrative,
            SimulatedCurves: simulated);
    }

    public async Task<byte[]> ExportYieldCurvesExcelAsync(CancellationToken ct = default)
    {
        var data = await GetYieldCurvesAsync(null, null, 1, 50, ct);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Yield_CentralBank_2026");

        var headers = new[]
        {
            "Mã QG", "Quốc gia", "Ngân hàng Trung ương", "Lãi suất ĐH (%)", "Lạm phát (%)", "Lãi thực (%)",
            "3M (%)", "1Y (%)", "2Y (%)", "5Y (%)", "10Y (%)", "30Y (%)", "2s10s Spread (bps)", "Lập trường NHTW"
        };
        for (int i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(1, i + 1);
            c.Value = headers[i];
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Font.Bold = true;
            ws.Column(i + 1).Width = i == 2 ? 32 : i == 13 ? 22 : 13;
        }
        ws.SheetView.FreezeRows(1);

        int r = 2;
        foreach (var item in data.Items)
        {
            ws.Cell(r, 1).Value = item.GeoCode;
            ws.Cell(r, 2).Value = item.GeoName;
            ws.Cell(r, 3).Value = item.CentralBank;
            ws.Cell(r, 4).Value = item.PolicyRatePct;
            ws.Cell(r, 5).Value = item.InflationPct;
            ws.Cell(r, 6).Value = item.RealPolicyRatePct;
            ws.Cell(r, 7).Value = item.Yield3M;
            ws.Cell(r, 8).Value = item.Yield1Y;
            ws.Cell(r, 9).Value = item.Yield2Y;
            ws.Cell(r, 10).Value = item.Yield5Y;
            ws.Cell(r, 11).Value = item.Yield10Y;
            ws.Cell(r, 12).Value = item.Yield30Y;
            ws.Cell(r, 13).Value = item.Spread2Y10YBps;
            ws.Cell(r, 14).Value = item.PolicyStance;
            r++;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportYieldCurvesPdfAsync(CancellationToken ct = default)
    {
        var data = await GetYieldCurvesAsync(null, null, 1, 50, ct);
        using var pdf = new PdfLayoutWriter(
            topLabel: "BÁO CÁO CHÍNH SÁCH TIỀN TỆ & LỢI SUẤT ĐA KHU VỰC",
            title: "ĐƯỜNG CONG LỢI SUẤT TRÁI PHIẾU & LÃI SUẤT NHTW 2026",
            subtitle: $"Theo dõi {data.TotalRegions} Ngân hàng Trung ương trọng điểm (Fed, SBV, ECB, PBOC, BOJ, BOE, RBI, MAS, BI, BOT)",
            metaRight:
            [
                $"US 2s10s: {data.Us2s10sSpreadBps:+0.#;-0.#;0} bps",
                $"VN-US Spread: {data.VnUsPolicySpreadBps:+0.#;-0.#;0} bps"
            ],
            footerLeft: "MacroFlow Atlas · Multi-Region Yield Curve & Central Bank Policy Tracker",
            landscape: true);

        pdf.AddKpiRow([
            ("Số NHTW theo dõi", $"{data.TotalRegions} ngân hàng", "Mỹ, VN, EU, TQ, Nhật, Anh, ASEAN", "teal"),
            ("Số đường cong đảo ngược", $"{data.InvertedCount}", "Spread 10Y - 2Y < 0 bps", data.InvertedCount > 0 ? "warn" : "ok"),
            ("US 2s10s Spread", $"{data.Us2s10sSpreadBps:+0.#;-0.#;0} bps", "Tín hiệu chu kỳ tín dụng USD", "slate"),
            ("Chênh lệch VN - Fed", $"{data.VnUsPolicySpreadBps:+0.#;-0.#;0} bps", "Áp lực tỷ giá & chi phí vốn VN", "ok")
        ]);

        pdf.AddSectionHeading("Bảng Tổng hợp Lãi suất Điều hành & Đường cong Lợi suất (3M → 30Y)");
        pdf.AddTable(
            headers: ["QG", "Ngân hàng Trung ương", "Policy", "CPI", "Real", "3M", "2Y", "5Y", "10Y", "30Y", "2s10s (bps)", "Lập trường"],
            weights: [0.6f, 2.2f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.9f, 1.5f],
            rows: data.Items.Select(x => (IReadOnlyList<string>)
            [
                x.GeoCode,
                $"{x.GeoName} · {x.CentralBank}",
                $"{x.PolicyRatePct:F2}%",
                $"{x.InflationPct:F2}%",
                $"{x.RealPolicyRatePct:+0.00;-0.00;0.00}%",
                $"{x.Yield3M:F2}%",
                $"{x.Yield2Y:F2}%",
                $"{x.Yield5Y:F2}%",
                $"{x.Yield10Y:F2}%",
                $"{x.Yield30Y:F2}%",
                $"{x.Spread2Y10YBps:+0;-0;0}",
                x.PolicyStance
            ]).ToList(),
            rightAlign: [false, false, true, true, true, true, true, true, true, true, true, false]);

        return pdf.Build();
    }

    private static async Task UpsertRowAsync(DbConnection conn, bool isPostgres, RegionYieldCurveDto row, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO "MacroYieldCurves" (
                "GeoCode", "GeoName", "CentralBank", "PolicyRatePct", "InflationPct", "RealPolicyRatePct",
                "Yield3M", "Yield1Y", "Yield2Y", "Yield5Y", "Yield10Y", "Yield30Y",
                "Spread2Y10YBps", "IsInverted", "PolicyStance", "FxSensitivityNote", "NextMeetingLabel", "UpdatedAtUtc"
            ) VALUES (
                @geo, @name, @cb, @pol, @inf, @real,
                @y3m, @y1y, @y2y, @y5y, @y10y, @y30y,
                @spread, @inv, @stance, @fx, @meet, @upd
            );
            """;
        AddParam(cmd, "@geo", row.GeoCode);
        AddParam(cmd, "@name", row.GeoName);
        AddParam(cmd, "@cb", row.CentralBank);
        AddParam(cmd, "@pol", row.PolicyRatePct);
        AddParam(cmd, "@inf", row.InflationPct);
        AddParam(cmd, "@real", row.RealPolicyRatePct);
        AddParam(cmd, "@y3m", row.Yield3M);
        AddParam(cmd, "@y1y", row.Yield1Y);
        AddParam(cmd, "@y2y", row.Yield2Y);
        AddParam(cmd, "@y5y", row.Yield5Y);
        AddParam(cmd, "@y10y", row.Yield10Y);
        AddParam(cmd, "@y30y", row.Yield30Y);
        AddParam(cmd, "@spread", row.Spread2Y10YBps);
        AddParam(cmd, "@inv", isPostgres ? row.IsInverted : (row.IsInverted ? 1 : 0));
        AddParam(cmd, "@stance", row.PolicyStance);
        AddParam(cmd, "@fx", row.FxSensitivityNote);
        AddParam(cmd, "@meet", row.NextMeetingLabel);
        AddParam(cmd, "@upd", row.UpdatedAtUtc.ToString("O"));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static RegionYieldCurveDto ReadRow(DbDataReader r)
    {
        static bool ReadBool(DbDataReader dr, int idx)
        {
            var raw = dr.GetValue(idx);
            return raw is bool b ? b : Convert.ToInt32(raw) != 0;
        }

        return new RegionYieldCurveDto(
            GeoCode: r.GetString(0),
            GeoName: r.GetString(1),
            CentralBank: r.GetString(2),
            PolicyRatePct: Convert.ToDouble(r.GetValue(3)),
            InflationPct: Convert.ToDouble(r.GetValue(4)),
            RealPolicyRatePct: Convert.ToDouble(r.GetValue(5)),
            Yield3M: Convert.ToDouble(r.GetValue(6)),
            Yield1Y: Convert.ToDouble(r.GetValue(7)),
            Yield2Y: Convert.ToDouble(r.GetValue(8)),
            Yield5Y: Convert.ToDouble(r.GetValue(9)),
            Yield10Y: Convert.ToDouble(r.GetValue(10)),
            Yield30Y: Convert.ToDouble(r.GetValue(11)),
            Spread2Y10YBps: Convert.ToDouble(r.GetValue(12)),
            IsInverted: ReadBool(r, 13),
            PolicyStance: r.GetString(14),
            FxSensitivityNote: r.GetString(15),
            NextMeetingLabel: r.GetString(16),
            UpdatedAtUtc: DateTimeOffset.TryParse(Convert.ToString(r.GetValue(17)), out var dto) ? dto : DateTimeOffset.UtcNow);
    }

    private static void AddParam(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }
}
