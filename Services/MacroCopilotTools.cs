using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;
using VinaCore.Core.Copilot;

namespace MacroFlowAtlas.Services;

public static partial class MacroCopilotHelper
{
    public static CopilotActorContext ResolveActor(HttpContext http)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            var uid = http.User.FindFirstValue("sub")
                ?? http.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? http.User.FindFirstValue("email")
                ?? http.User.Identity.Name
                ?? "macro-analyst";

            var roles = http.User.FindAll(ClaimTypes.Role)
                .Concat(http.User.FindAll("role"))
                .Concat(http.User.FindAll("roles"))
                .SelectMany(c => c.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (roles.Count == 0)
            {
                roles.Add("MacroAnalyst");
            }

            return new CopilotActorContext(
                UserId: uid,
                Email: http.User.FindFirstValue("email") ?? http.User.FindFirstValue(ClaimTypes.Email),
                FullName: http.User.FindFirstValue("name") ?? http.User.FindFirstValue(ClaimTypes.Name) ?? "Nhà phân tích vĩ mô",
                Roles: roles,
                IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }

        if (http.Request.Headers.TryGetValue("X-Copilot-Role", out var roleHdr) && !string.IsNullOrWhiteSpace(roleHdr))
        {
            var requestedRoles = roleHdr.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            return new CopilotActorContext(
                UserId: http.Request.Headers["X-Copilot-User"].FirstOrDefault() ?? "macro-header-actor",
                Email: null,
                FullName: "Nhà phân tích Vĩ mô",
                Roles: requestedRoles.Count > 0 ? requestedRoles : ["Guest"],
                IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }

        return new CopilotActorContext(
            UserId: "macro_analyst_public",
            Email: null,
            FullName: "Nhà phân tích vĩ mô & Quản lý danh mục",
            Roles: ["MacroAnalyst", "PortfolioManager"],
            IpAddress: http.Connection.RemoteIpAddress?.ToString());
    }

    public static double? ExtractShockValue(string? query, params string[] cues)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;
        var norm = VinaVietnameseIntentRouter.Normalize(query);
        foreach (var cue in cues)
        {
            var idx = norm.IndexOf(cue, StringComparison.Ordinal);
            if (idx < 0) continue;
            var slice = norm[idx..Math.Min(norm.Length, idx + 32)];
            var m = SignedNumberRegex().Match(slice);
            if (m.Success && double.TryParse(m.Groups[1].Value.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var num))
            {
                return num;
            }
        }
        return null;
    }

    [GeneratedRegex(@"([+-]?\d+(?:[.,]\d+)?)")]
    private static partial Regex SignedNumberRegex();
}

public sealed class GetYieldCurveAndCentralBankRatesTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "get_yield_curve_and_central_bank_rates";
    public string DisplayName => "Đường Cong Lợi Suất & Lãi Suất NHTW";
    public string Description => "Đọc đường cong lợi suất (3M -> 30Y), spread 2s10s, lạm phát và lãi suất chính sách của 10 nền kinh tế trọng yếu (Fed, SBV, ECB, PBOC, BOJ...).";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["MacroAnalyst", "PortfolioManager", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("geoCode", "string", "Mã quốc gia/khu vực cần lọc (VD: US, VN, EU, JP, CN)", false),
        new("stance", "string", "Lập trường chính sách (Easing, Hold, Hike)", false),
        new("query", "string", "Câu hỏi tra cứu lãi suất NHTW & đường cong lợi suất", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "duong cong loi suat", "loi suat", "lai suat nhtw", "nhtw", "yield curve", "fed", "sbv", "ecb", "boj", "pboc", "spread", "10 nen kinh te"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var yieldSvc = scope.ServiceProvider.GetRequiredService<MonetaryYieldService>();

        var geo = arguments.TryGetValue("geoCode", out var gObj) ? gObj?.ToString()?.Trim() : null;
        var stance = arguments.TryGetValue("stance", out var sObj) ? sObj?.ToString()?.Trim() : null;
        var resp = await yieldSvc.GetYieldCurvesAsync(geo, stance, 1, 15, ct);

        var rows = resp.Items.Select(x => (IReadOnlyList<string>)
        [
            $"{x.GeoCode} ({x.GeoName})",
            x.CentralBank,
            $"{x.PolicyRatePct:0.2}%",
            $"{x.InflationPct:0.2}%",
            $"{x.Yield2Y:0.2}% / {x.Yield10Y:0.2}%",
            $"{x.Spread2Y10YBps:+0.0;-0.0;0} bps",
            x.PolicyStance
        ]).ToList();

        return new CopilotToolResult(
            Summary: $"Theo dõi {resp.TotalRegions} nền kinh tế NHTW: Spread 2s10s Hoa Kỳ = {resp.Us2s10sSpreadBps:+0.0;-0.0;0} bps | Chênh lệch lãi suất CS VN–US = {resp.VnUsPolicySpreadBps:+0.0;-0.0;0} bps | Số đường cong đảo ngược: {resp.InvertedCount}.",
            Table: new CopilotTableData(
                Title: $"Đường cong Lợi suất & Lãi suất NHTW ({resp.Items.Count} khu vực)",
                Columns: ["Khu vực", "Ngân hàng TW", "Lãi suất CS", "Lạm phát", "2Y / 10Y", "2s10s", "Lập trường"],
                Rows: rows),
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Lãi suất & Kịch bản", "xlsx", "/api/v1/export/scenario-brief.xlsx"),
                new CopilotExportLink("Xuất PDF Báo cáo Vĩ mô", "pdf", "/api/v1/export/macro.pdf")
            ]);
    }
}

public sealed class ListMacroCapitalFlowSignalsTool(
    IServiceScopeFactory scopeFactory,
    RealtimeFeedState realtimeState) : IVinaCopilotTool
{
    public string Name => "list_macro_capital_flow_signals";
    public string DisplayName => "Tín Hiệu Dòng Vốn Vĩ Mô & Tỷ Giá Live";
    public string Description => "Đọc các hành lang dòng vốn vĩ mô trọng yếu trong DB, tín hiệu ngành mới nổi và snapshot tỷ giá FX / Crypto / Tin kinh tế Live.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["MacroAnalyst", "PortfolioManager", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("year", "integer", "Năm theo dõi (mặc định 2026)", false),
        new("sectorCode", "string", "Mã ngành (SCIENCE, INDUSTRY, ENERGY, SERVICES...)", false),
        new("query", "string", "Câu hỏi tra cứu dòng vốn vĩ mô", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "tin hieu dong von", "dong von vi mo", "capital flow", "hanh lang", "ty gia fx", "tin tuc live", "emerging", "macro signal"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var flowSvc = scope.ServiceProvider.GetRequiredService<IMacroFlowService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var year = 2026;
        if (arguments.TryGetValue("year", out var yObj) && yObj is not null && int.TryParse(yObj.ToString(), out var parsedYear))
        {
            year = parsedYear;
        }
        var sector = arguments.TryGetValue("sectorCode", out var secObj) ? secObj?.ToString()?.Trim() : "ALL";

        var edges = await flowSvc.GetFlowsAsync(year, sector, level: 1, ct: ct);
        var signals = await db.EmergingIndustrySignals.AsNoTracking()
            .OrderByDescending(s => s.ConfidenceScore)
            .Take(4)
            .ToListAsync(ct);

        var snap = realtimeState.GetSnapshot();
        var eur = snap.FxRates.FirstOrDefault(x => x.Currency == "EUR")?.RatePerUsd ?? 0.92;
        var cny = snap.FxRates.FirstOrDefault(x => x.Currency == "CNY")?.RatePerUsd ?? 7.24;
        var jpy = snap.FxRates.FirstOrDefault(x => x.Currency == "JPY")?.RatePerUsd ?? 152.4;
        var btc = snap.CryptoWatch.FirstOrDefault(x => x.Symbol == "BTC")?.PriceUsd ?? 91500;
        var topNews = snap.News.FirstOrDefault()?.Title ?? "Đang cập nhật tin kinh tế toàn cầu";

        var topFlows = edges.OrderByDescending(e => e.VolumeBillionUsd).Take(7).ToList();
        var rows = topFlows.Select(e => (IReadOnlyList<string>)
        [
            $"{e.SourceGeoCode} → {e.TargetGeoCode}",
            e.SectorCode,
            $"${e.VolumeBillionUsd:N1}B",
            $"{e.GrowthRatePct:+0.1;-0.1;0}%",
            $"{e.FlowIntensity}/100",
            e.DirectionLabel
        ]).ToList();

        var sigLabel = signals.Count > 0
            ? string.Join("; ", signals.Select(s => $"{s.Name} ({s.ConfidenceScore:0}đ)"))
            : "Bán dẫn AI, Năng lượng sạch, Chuỗi cung ứng ASEAN";

        return new CopilotToolResult(
            Summary: $"Dòng vốn Vĩ mô {year} ({edges.Count} hành lang): Live FX USD/CNY={cny:0.3}, USD/EUR={eur:0.3}, USD/JPY={jpy:0.1}, BTC=${btc:N0}. Tín hiệu mới nổi: {sigLabel}. Tin mới: {topNews}.",
            Table: new CopilotTableData(
                Title: $"Top {topFlows.Count} Hành lang Dòng vốn Vĩ mô ({year})",
                Columns: ["Hành lang", "Ngành", "Quy mô", "Tăng trưởng", "Cường độ", "Nhãn dòng vốn"],
                Rows: rows),
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Bản đồ 2026–2036", "xlsx", "/api/v1/export/macro.xlsx"),
                new CopilotExportLink("Xuất PDF Báo cáo Vĩ mô", "pdf", "/api/v1/export/macro.pdf")
            ]);
    }
}

public sealed class RunMacroShockSimulationTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "run_macro_shock_simulation";
    public string DisplayName => "Mô Phỏng Cú Sốc Vĩ Mô (Stress Test)";
    public string Description => "Chạy mô phỏng tác động lan tỏa của sốc tỷ giá USD/VND, cước biển, thuế quan và lãi suất lên GDP 9 ngành & biên lợi nhuận sản phẩm.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["MacroAnalyst", "PortfolioManager", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("geoCode", "string", "Mã quốc gia (VN, US, CN, WORLD)", false),
        new("usdVndChangePct", "number", "Biến động USD/VND (%)", false),
        new("freightSpikePct", "number", "Biến động cước biển (%)", false),
        new("tariffShockPct", "number", "Sốc thuế quan (%)", false),
        new("interestRateBps", "number", "Biến động lãi suất (bps)", false),
        new("query", "string", "Mô tả kịch bản sốc tiếng Việt", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "mo phong soc", "cu soc vi mo", "shock", "stress test", "cuoc bien", "thue quan", "kich ban", "mo phong"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var sim = scope.ServiceProvider.GetRequiredService<MacroScenarioSimulatorService>();

        var rawQuery = arguments.TryGetValue("query", out var qObj) ? qObj?.ToString() : null;
        var geo = arguments.TryGetValue("geoCode", out var gObj) && !string.IsNullOrWhiteSpace(gObj?.ToString())
            ? gObj!.ToString()!.Trim().ToUpperInvariant()
            : "VN";

        var usdShock = ParseDoubleArg(arguments, "usdVndChangePct")
            ?? MacroCopilotHelper.ExtractShockValue(rawQuery, "usd/vnd", "ty gia")
            ?? 5.0;
        var freightShock = ParseDoubleArg(arguments, "freightSpikePct")
            ?? MacroCopilotHelper.ExtractShockValue(rawQuery, "cuoc bien", "cuoc", "freight")
            ?? 30.0;
        var tariffShock = ParseDoubleArg(arguments, "tariffShockPct")
            ?? MacroCopilotHelper.ExtractShockValue(rawQuery, "thue quan", "tariff")
            ?? 15.0;
        var rateBps = ParseDoubleArg(arguments, "interestRateBps")
            ?? MacroCopilotHelper.ExtractShockValue(rawQuery, "lai suat", "bps")
            ?? 50.0;

        var req = new MacroShockRequest
        {
            GeoCode = geo,
            Year = 2026,
            UsdVndChangePct = Math.Clamp(usdShock, -30, 50),
            CnyVndChangePct = Math.Round(usdShock * 0.6, 1),
            FreightSpikePct = Math.Clamp(freightShock, -50, 200),
            TariffShockPct = Math.Clamp(tariffShock, -25, 60),
            OilPriceChangePct = 8.0,
            InterestRateBps = Math.Clamp(rateBps, -400, 600)
        };

        var result = await sim.SimulateAsync(req, ct);
        var rows = result.ImpactedSectors.Take(9).Select(s => (IReadOnlyList<string>)
        [
            s.SectorName,
            $"{s.BaselineGrowthPct:0.2}%",
            $"{s.SimulatedGrowthPct:0.2}%",
            $"{s.GrowthDeltaPct:+0.2;-0.2;0}%",
            $"{s.GdpDeltaUsdBn:+0.2;-0.2;0}B$",
            s.ImpactVerdict
        ]).ToList();

        var pdfQuery = $"geoCode={Uri.EscapeDataString(result.GeoCode)}&usdVndPct={req.UsdVndChangePct.ToString(CultureInfo.InvariantCulture)}&freightPct={req.FreightSpikePct.ToString(CultureInfo.InvariantCulture)}&tariffPct={req.TariffShockPct.ToString(CultureInfo.InvariantCulture)}&rateBps={req.InterestRateBps.ToString(CultureInfo.InvariantCulture)}";

        return new CopilotToolResult(
            Summary: $"Mô phỏng Sốc tại {result.GeoName} ({result.Year}) [USD/VND {req.UsdVndChangePct:+0.0;-0.0;0}%, Cước {req.FreightSpikePct:+0.0;-0.0;0}%, Thuế {req.TariffShockPct:+0.0;-0.0;0}%]: Điểm rủi ro **{result.ShockSeverityScore:0.1}/100 ({result.RiskTier})**, GDP dự phóng thay đổi **{result.TotalGdpDeltaUsdBn:+0.2;-0.2;0} tỷ USD**, biên gộp TB giảm từ {result.AvgBaselineMarginPct:0.1}% còn {result.AvgSimulatedMarginPct:0.1}%.",
            Table: new CopilotTableData(
                Title: $"Tác động Cú sốc Vĩ mô lên 9 Ngành ({result.GeoName})",
                Columns: ["Ngành vĩ mô", "Tăng trưởng gốc", "Sau sốc", "Biến động", "GDP +/-", "Đánh giá"],
                Rows: rows),
            ExportLinks:
            [
                new CopilotExportLink("Xuất PDF Executive Brief", "pdf", $"/api/v1/export/executive-brief.pdf?{pdfQuery}"),
                new CopilotExportLink("Xuất Excel Kịch bản Sốc", "xlsx", $"/api/v1/export/scenario-brief.xlsx?{pdfQuery}")
            ],
            EntityCode: result.GeoCode);
    }

    private static double? ParseDoubleArg(IReadOnlyDictionary<string, object?> args, string key)
    {
        if (!args.TryGetValue(key, out var val) || val is null) return null;
        return double.TryParse(val.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var num) ? num : null;
    }
}

public sealed partial class AddWatchlistAlertDraftTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "add_watchlist_alert_draft";
    public string DisplayName => "Thêm Quy Tắc Cảnh Báo Watchlist";
    public string Description => "Thêm quy tắc Watchlist theo dõi ngưỡng Tỷ giá (CNY/VND, USD/VND), Dầu Brent, Vàng XAU hoặc Cước Biển FEU vào DB (yêu cầu Thẻ Xác Nhận).";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["MacroAnalyst", "PortfolioManager", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("ruleName", "string", "Tên quy tắc cảnh báo", true),
        new("assetOrMetricCode", "string", "Mã chỉ số: CNY/VND | USD/VND | BRENT_OIL | GOLD_XAU | FREIGHT_TEU | BTC", true),
        new("comparator", "string", "Toán tử: GT | GTE | LT | LTE", false, ["GT", "GTE", "LT", "LTE"]),
        new("thresholdValue", "number", "Ngưỡng kích hoạt", true),
        new("severity", "string", "Mức độ: Info | Warning | Critical", false, ["Info", "Warning", "Critical"]),
        new("query", "string", "Câu lệnh tiếng Việt", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "them canh bao", "watchlist", "quy tac canh bao", "canh bao ty gia", "theo doi nguong", "tao canh bao", "alert rule"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var watchSvc = scope.ServiceProvider.GetRequiredService<MacroWatchlistService>();

        var rawQuery = arguments.TryGetValue("query", out var qObj) ? qObj?.ToString() ?? string.Empty : string.Empty;
        var norm = VinaVietnameseIntentRouter.Normalize(rawQuery);

        var metric = arguments.TryGetValue("assetOrMetricCode", out var mObj) && !string.IsNullOrWhiteSpace(mObj?.ToString())
            ? mObj!.ToString()!.Trim().ToUpperInvariant()
            : DetectMetric(norm);

        var (category, defaultUnit, defaultThreshold) = metric switch
        {
            "USD/VND" => ("FX", "VND", 25800d),
            "USD/CNY" => ("FX", "CNY", 7.35d),
            "BRENT_OIL" => ("Commodity", "USD/thùng", 85d),
            "GOLD_XAU" => ("Commodity", "USD/oz", 2750d),
            "FREIGHT_TEU" => ("Freight", "USD/FEU", 3500d),
            "BTC" => ("FX", "USD", 95000d),
            "VN_SERVICES_GROWTH" => ("Macro", "% YoY", 7.0d),
            _ => ("FX", "VND", 3600d)
        };

        double threshold = defaultThreshold;
        if (arguments.TryGetValue("thresholdValue", out var tObj) && tObj is not null &&
            double.TryParse(tObj.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedThr) && parsedThr > 0)
        {
            threshold = parsedThr;
        }
        else
        {
            var mNum = ThresholdNumberRegex().Match(norm);
            if (mNum.Success && double.TryParse(mNum.Groups[1].Value.Replace(".", string.Empty).Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var qThr) && qThr > 0)
            {
                threshold = qThr;
            }
        }

        var comparator = arguments.TryGetValue("comparator", out var cmpObj) && !string.IsNullOrWhiteSpace(cmpObj?.ToString())
            ? cmpObj!.ToString()!.Trim().ToUpperInvariant()
            : (norm.Contains("duoi", StringComparison.Ordinal) || norm.Contains("thap hon", StringComparison.Ordinal) ? "LT" : "GT");

        var ruleName = arguments.TryGetValue("ruleName", out var rnObj) && !string.IsNullOrWhiteSpace(rnObj?.ToString())
            ? rnObj!.ToString()!.Trim()
            : $"Cảnh báo {metric} {(comparator is "LT" or "LTE" ? "<" : ">")} {threshold:N0} {defaultUnit}";

        var severity = arguments.TryGetValue("severity", out var sevObj) && !string.IsNullOrWhiteSpace(sevObj?.ToString())
            ? sevObj!.ToString()!.Trim()
            : "Warning";

        var created = await watchSvc.CreateRuleAsync(new UpsertWatchAlertRuleRequest
        {
            RuleCode = $"WATCH-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            RuleName = ruleName,
            AssetOrMetricCode = metric,
            Category = category,
            Comparator = comparator,
            ThresholdValue = threshold,
            Unit = defaultUnit,
            Severity = severity,
            IsEnabled = true,
            Notes = $"Khởi tạo qua MacroCopilot bởi {actor.FullName ?? actor.UserId}"
        }, ct);

        return new CopilotToolResult(
            Summary: $"Đã thêm quy tắc Watchlist **{created.RuleCode}** ({created.RuleName}): Theo dõi {created.AssetOrMetricCode} {created.Comparator} {created.ThresholdValue:N2} {created.Unit} (Mức {created.Severity}).",
            Table: new CopilotTableData(
                Title: $"Quy tắc Watchlist Mới ({created.RuleCode})",
                Columns: ["Mã quy tắc", "Tên cảnh báo", "Chỉ số", "Ngưỡng", "Mức độ", "Trạng thái"],
                Rows:
                [
                    [
                        created.RuleCode,
                        created.RuleName,
                        created.AssetOrMetricCode,
                        $"{created.Comparator} {created.ThresholdValue:N2} {created.Unit}",
                        created.Severity,
                        created.IsEnabled ? "Đang bật" : "Tắt"
                    ]
                ]),
            EntityCode: created.RuleCode);
    }

    private static string DetectMetric(string norm)
    {
        if (norm.Contains("usd/vnd", StringComparison.Ordinal) || norm.Contains("usdvnd", StringComparison.Ordinal)) return "USD/VND";
        if (norm.Contains("usd/cny", StringComparison.Ordinal)) return "USD/CNY";
        if (norm.Contains("dau", StringComparison.Ordinal) || norm.Contains("brent", StringComparison.Ordinal)) return "BRENT_OIL";
        if (norm.Contains("vang", StringComparison.Ordinal) || norm.Contains("gold", StringComparison.Ordinal)) return "GOLD_XAU";
        if (norm.Contains("cuoc", StringComparison.Ordinal) || norm.Contains("freight", StringComparison.Ordinal)) return "FREIGHT_TEU";
        if (norm.Contains("btc", StringComparison.Ordinal) || norm.Contains("bitcoin", StringComparison.Ordinal)) return "BTC";
        return "CNY/VND";
    }

    [GeneratedRegex(@"(?:vuot|tren|qua|duoi|nguong|>|<|>=|<=)\s*(\d+(?:[.,]\d+)*)")]
    private static partial Regex ThresholdNumberRegex();
}
