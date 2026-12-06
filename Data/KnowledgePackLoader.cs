using System.Text.Json;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Data;

/// <summary>
/// Bộ nạp tự động các gói tri thức JSON đặt trong thư mục KnowledgeBase/ khi khởi động hoặc khi yêu cầu reload.
/// Hỗ trợ nạp đầy đủ 4 cấu trúc: dossiers[], transitions[] (kèm ModernAnalog), futureIndustries2036[] và granularNodes[].
/// </summary>
public static class KnowledgePackLoader
{
    /// <summary>
    /// Đọc tất cả tệp *.json trong KnowledgeBase/ và nạp idempotent vào DB.
    /// </summary>
    public static async Task<(int Inserted, int Updated, int FilesProcessed)> LoadPacksAsync(
        AppDbContext db,
        string? customDirectory = null,
        CancellationToken ct = default)
    {
        var dir = customDirectory ?? ResolveKnowledgeBaseDirectory();
        if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
        {
            return (0, 0, 0);
        }

        var files = Directory.GetFiles(dir, "*.json", SearchOption.TopDirectoryOnly)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (files.Count == 0)
        {
            return (0, 0, 0);
        }

        int inserted = 0;
        int updated = 0;

        foreach (var file in files)
        {
            try
            {
                var jsonText = await File.ReadAllTextAsync(file, ct);
                if (string.IsNullOrWhiteSpace(jsonText)) continue;

                using var doc = JsonDocument.Parse(jsonText);
                var root = doc.RootElement;
                string rootPillar = root.ValueKind == JsonValueKind.Object
                    ? ReadStr(root, "pillar", "Pillar", "domainPillar", "DomainPillar")
                    : string.Empty;
                if (string.IsNullOrWhiteSpace(rootPillar))
                {
                    rootPillar = InferPillarFromFileName(file);
                }

                // 1. Nạp mảng dossiers[]
                foreach (var el in ExtractNamedArray(root, "dossiers", "Dossiers", "documents", "Documents"))
                {
                    var (ins, upd) = await UpsertDossierAsync(db, el, rootPillar, ct);
                    inserted += ins;
                    updated += upd;
                }

                // 2. Nạp mảng transitions[] (chuyển đổi thay thế ngành từ Cổ đại -> 2036)
                foreach (var el in ExtractNamedArray(root, "transitions", "Transitions"))
                {
                    var (ins, upd) = await UpsertTransitionAsync(db, el, ct);
                    inserted += ins;
                    updated += upd;
                }

                // 3. Nạp mảng futureIndustries2036[] -> EmergingIndustrySignals
                foreach (var el in ExtractNamedArray(root, "futureIndustries2036", "FutureIndustries2036"))
                {
                    var (ins, upd) = await UpsertFutureSignalAsync(db, el, ct);
                    inserted += ins;
                    updated += upd;
                }

                // 4. Nạp mảng granularNodes[] -> GeoNodes
                foreach (var el in ExtractNamedArray(root, "granularNodes", "GranularNodes"))
                {
                    var (ins, upd) = await UpsertGranularNodeAsync(db, el, ct);
                    inserted += ins;
                    updated += upd;
                }

                await db.SaveChangesAsync(ct);
            }
            catch
            {
                // Xóa trạng thái lỗi khỏi ChangeTracker để các tệp JSON kế tiếp không bị kẹt
                db.ChangeTracker.Clear();
            }
        }

        return (inserted, updated, files.Count);
    }

    private static async Task<(int Ins, int Upd)> UpsertDossierAsync(
        AppDbContext db,
        JsonElement el,
        string rootPillar,
        CancellationToken ct)
    {
        if (el.ValueKind != JsonValueKind.Object) return (0, 0);

        var title = ReadStr(el, "title", "Title", "name", "Name");
        var narrative = ReadStr(el,
            "fullNarrative", "FullNarrative", "narrative", "Narrative",
            "capexWaveNarrative", "capexMultiplierMechanism", "mechanismExplanation",
            "summary", "Summary");
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(narrative)) return (0, 0);

        var pillar = ReadStr(el, "domainPillar", "DomainPillar", "pillar", "Pillar");
        if (string.IsNullOrWhiteSpace(pillar)) pillar = rootPillar;

        var era = ReadStr(el, "era", "Era");
        if (string.IsNullOrWhiteSpace(era)) era = "Hiện đại";

        int yearStart = ReadInt(el, 2024, "yearStart", "YearStart", "year", "Year");
        int yearEnd = ReadInt(el, Math.Max(yearStart, 2036), "yearEnd", "YearEnd");
        var yearRange = ReadStr(el, "yearRange", "YearRange", "timeHorizon", "timeWindow", "period");
        if (string.IsNullOrWhiteSpace(yearRange))
        {
            yearRange = $"{FormatYearStr(yearStart)}–{FormatYearStr(yearEnd)}";
        }

        var geo = NormalizeGeoCode(ReadStr(el, "geoCode", "GeoCode", "geoScope", "geoFocus", "region"));
        var sector = ReadStr(el, "sectorCode", "SectorCode", "sector");
        if (string.IsNullOrWhiteSpace(sector)) sector = InferSectorFromText($"{title} {narrative}");

        var demand = ReadStr(el, "demandDrivers", "DemandDrivers", "macroDrivers", "upstreamDriver", "supportingIndustryPull");
        var capital = ReadStr(el, "capitalFlowMechanism", "CapitalFlowMechanism", "costCurveAnalysis", "capitalToLocalSpillover");
        var policy = ReadStr(el, "policyContext", "PolicyContext", "policyAndRegulatoryLandscape", "supplyChainBottlenecks");
        var globalTrend = ReadStr(el, "globalTrendSummary", "GlobalTrendSummary", "serviceSectorImpact", "serviceEconomyImpact2027_2036", "targetServiceLayer", "vietnamAndRegionalOutlook2036");
        var affected = ReadStr(el, "affectedSubIndustries", "AffectedSubIndustries", "subIndustryCodes", "subIndustryCode");
        var emerging = ReadStr(el, "emergingOpportunities", "EmergingOpportunities", "strategicImplications", "vietnamAndSeaImplication", "stance");
        var (source, url) = ReadEvidence(el);

        var normTitle = Truncate(title, 250);
        var existing = await db.EconomicKnowledgeDocs
            .FirstOrDefaultAsync(x => x.Title == normTitle && x.GeoCode == geo, ct);

        if (existing != null)
        {
            existing.DomainPillar = Truncate(pillar, 110);
            existing.Era = Truncate(era, 60);
            existing.YearRange = Truncate(yearRange, 60);
            existing.Year = yearEnd > 0 ? yearEnd : yearStart;
            existing.SectorCode = Truncate(sector, 30);
            existing.FullNarrative = Truncate(narrative, 3900);
            existing.DemandDrivers = Truncate(demand, 950);
            existing.CapitalFlowMechanism = Truncate(capital, 950);
            existing.PolicyContext = Truncate(policy, 950);
            existing.GlobalTrendSummary = Truncate(globalTrend, 950);
            existing.AffectedSubIndustries = Truncate(affected, 580);
            existing.EmergingOpportunities = Truncate(emerging, 780);
            existing.EvidenceSource = Truncate(source, 150);
            existing.EvidenceUrl = Truncate(url, 490);
            return (0, 1);
        }

        db.EconomicKnowledgeDocs.Add(new EconomicKnowledgeDoc
        {
            Title = normTitle,
            DomainPillar = Truncate(pillar, 110),
            Era = Truncate(era, 60),
            YearRange = Truncate(yearRange, 60),
            Year = yearEnd > 0 ? yearEnd : yearStart,
            GeoCode = Truncate(geo, 60),
            SectorCode = Truncate(sector, 30),
            FullNarrative = Truncate(narrative, 3900),
            DemandDrivers = Truncate(demand, 950),
            CapitalFlowMechanism = Truncate(capital, 950),
            PolicyContext = Truncate(policy, 950),
            GlobalTrendSummary = Truncate(globalTrend, 950),
            AffectedSubIndustries = Truncate(affected, 580),
            EmergingOpportunities = Truncate(emerging, 780),
            EvidenceSource = Truncate(source, 150),
            EvidenceUrl = Truncate(url, 490)
        });
        return (1, 0);
    }

    private static async Task<(int Ins, int Upd)> UpsertTransitionAsync(
        AppDbContext db,
        JsonElement el,
        CancellationToken ct)
    {
        if (el.ValueKind != JsonValueKind.Object) return (0, 0);

        var fromName = ReadStr(el, "fromIndustryName", "FromIndustryName", "fromIndustry", "FromIndustry");
        var toName = ReadStr(el, "toIndustryName", "ToIndustryName", "toIndustry", "ToIndustry");
        if (string.IsNullOrWhiteSpace(fromName) || string.IsNullOrWhiteSpace(toName)) return (0, 0);

        var geo = NormalizeGeoCode(ReadStr(el, "geoCode", "GeoCode"));
        int fromYear = ReadInt(el, 2026, "fromYear", "FromYear");
        int toYear = ReadInt(el, 2036, "toYear", "ToYear");

        var horizon = ReadStr(el, "timeHorizon", "TimeHorizon");
        if (!string.IsNullOrWhiteSpace(horizon) && horizon.Contains('-'))
        {
            var parts = horizon.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 2 && int.TryParse(parts[0], out int hy1) && int.TryParse(parts[1], out int hy2))
            {
                fromYear = hy1;
                toYear = hy2;
            }
        }

        var fromSec = ReadStr(el, "fromSectorCode", "FromSectorCode");
        if (string.IsNullOrWhiteSpace(fromSec)) fromSec = InferSectorFromText(fromName);
        var toSec = ReadStr(el, "toSectorCode", "ToSectorCode");
        if (string.IsNullOrWhiteSpace(toSec)) toSec = InferSectorFromText(toName);

        var fromSub = ReadStr(el, "fromSubIndustryCode", "FromSubIndustryCode");
        var toSub = ReadStr(el, "toSubIndustryCode", "ToSubIndustryCode");
        var subType = ReadStr(el, "substitutionType", "SubstitutionType", "substitutionLaw", "SubstitutionLaw");
        if (string.IsNullOrWhiteSpace(subType)) subType = "Thay thế công nghệ";

        double capShift = ReadDouble(el, 70.0, "capitalShiftPct", "CapitalShiftPct");
        double wfShift = ReadDouble(el, 48.0, "workforceShiftPct", "WorkforceShiftPct");
        var mech = ReadStr(el, "mechanism", "Mechanism", "downstreamServiceImpact");
        var (evTitle, evUrl) = ReadEvidence(el);
        var advice = ReadStr(el, "futureActionAdvice", "FutureActionAdvice", "futureLesson", "FutureLesson", "actionablePlaybook");
        var modernAnalog = ReadStr(el, "modernAnalog", "ModernAnalog");
        if (string.IsNullOrWhiteSpace(modernAnalog))
        {
            modernAnalog = fromYear < 1950
                ? $"Nhịp lặp 2026–2036: {advice}"
                : $"Chuyển dịch song hành toàn cầu 2026–2036 sang {Truncate(toName, 80)}.";
        }

        var normFrom = Truncate(fromName, 175);
        var normTo = Truncate(toName, 175);

        var existing = await db.IndustryTransitions.FirstOrDefaultAsync(x =>
            x.GeoCode == geo && x.FromYear == fromYear && x.ToYear == toYear &&
            x.FromIndustryName == normFrom && x.ToIndustryName == normTo, ct);

        if (existing != null)
        {
            existing.FromSectorCode = Truncate(fromSec, 30);
            existing.ToSectorCode = Truncate(toSec, 30);
            existing.SubstitutionType = Truncate(subType, 60);
            existing.CapitalShiftPct = capShift;
            existing.WorkforceShiftPct = wfShift;
            existing.Mechanism = Truncate(mech, 880);
            existing.EvidenceTitle = Truncate(evTitle, 230);
            existing.EvidenceUrl = Truncate(evUrl, 490);
            existing.FutureActionAdvice = Truncate(advice, 580);
            existing.ModernAnalog = Truncate(modernAnalog, 580);
            return (0, 1);
        }

        db.IndustryTransitions.Add(new IndustryTransition
        {
            GeoCode = Truncate(geo, 60),
            FromYear = fromYear,
            ToYear = toYear,
            FromSectorCode = Truncate(fromSec, 30),
            FromSubIndustryCode = string.IsNullOrWhiteSpace(fromSub) ? null : Truncate(fromSub, 45),
            FromIndustryName = normFrom,
            ToSectorCode = Truncate(toSec, 30),
            ToSubIndustryCode = string.IsNullOrWhiteSpace(toSub) ? null : Truncate(toSub, 45),
            ToIndustryName = normTo,
            SubstitutionType = Truncate(subType, 60),
            CapitalShiftPct = capShift,
            WorkforceShiftPct = wfShift,
            Mechanism = Truncate(mech, 880),
            EvidenceTitle = Truncate(evTitle, 230),
            EvidenceUrl = Truncate(evUrl, 490),
            FutureActionAdvice = Truncate(advice, 580),
            ModernAnalog = Truncate(modernAnalog, 580)
        });
        return (1, 0);
    }

    private static async Task<(int Ins, int Upd)> UpsertFutureSignalAsync(
        AppDbContext db,
        JsonElement el,
        CancellationToken ct)
    {
        if (el.ValueKind != JsonValueKind.Object) return (0, 0);

        var name = ReadStr(el, "name", "Name");
        if (string.IsNullOrWhiteSpace(name)) return (0, 0);

        var normName = Truncate(name, 175);
        var sector = ReadStr(el, "sectorCode", "SectorCode");
        if (string.IsNullOrWhiteSpace(sector)) sector = "SERVICES";
        double cagr = ReadDouble(el, 14.0, "tenYearCagrPct", "TenYearCagrPct");
        double score = ReadDouble(el, 85.0, "globalScore", "GlobalScore", "confidenceScore");
        var r1 = ReadStr(el, "roadmap1to3Y", "Roadmap1to3Y");
        var r3 = ReadStr(el, "roadmap3to10Y", "Roadmap3to10Y");
        var replaces = ReadStr(el, "replacesIndustry", "ReplacesIndustry");
        var url = SanitizeHttpUrl(ReadStr(el, "evidenceUrl", "EvidenceUrl"), "https://www.weforum.org/");

        var actionPath = string.Join(" | ", new[] { r1, r3 }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var triggers = JsonSerializer.Serialize(new[] { "2026–2036", replaces }.Where(s => !string.IsNullOrWhiteSpace(s)));

        var existing = await db.EmergingIndustrySignals.FirstOrDefaultAsync(x => x.Name == normName, ct);
        if (existing != null)
        {
            existing.TenYearCagrPct = cagr;
            existing.ConfidenceScore = score;
            existing.ActionablePath = Truncate(actionPath, 680);
            existing.EvidenceUrl = Truncate(url, 490);
            return (0, 1);
        }

        db.EmergingIndustrySignals.Add(new EmergingIndustrySignal
        {
            Name = normName,
            ParentSectorCode = Truncate(sector, 30),
            TriggerKeywordsJson = Truncate(triggers, 780),
            GeoCode = "WORLD",
            DetectedYear = 2026,
            MaturityStage = "Emerging",
            TenYearCagrPct = cagr,
            ConfidenceScore = score,
            ActionablePath = Truncate(actionPath, 680),
            EvidenceUrl = Truncate(url, 490)
        });
        return (1, 0);
    }

    private static async Task<(int Ins, int Upd)> UpsertGranularNodeAsync(
        AppDbContext db,
        JsonElement el,
        CancellationToken ct)
    {
        if (el.ValueKind != JsonValueKind.Object) return (0, 0);
        var code = ReadStr(el, "code", "Code");
        var name = ReadStr(el, "name", "Name");
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) return (0, 0);

        var summary = ReadStr(el, "outlook2036", "serviceDriverNote", "administrativeNote2025");
        var existing = await db.GeoNodes.FirstOrDefaultAsync(x => x.Code == code, ct);
        if (existing != null)
        {
            if (!string.IsNullOrWhiteSpace(summary))
            {
                existing.Summary = Truncate(summary, 950);
                return (0, 1);
            }
            return (0, 0);
        }

        int lvl = ReadInt(el, 4, "level", "Level");
        db.GeoNodes.Add(new GeoNode
        {
            Code = Truncate(code, 60),
            Name = Truncate(name, 175),
            NameEn = Truncate(ReadStr(el, "nameEn", "NameEn"), 175),
            Level = lvl,
            ParentCode = Truncate(ReadStr(el, "parentCode", "ParentCode"), 64),
            Lat = ReadDouble(el, 21.0285, "lat", "Lat"),
            Lng = ReadDouble(el, 105.8542, "lng", "Lng"),
            ZoomMin = lvl <= 2 ? 6 : (lvl == 3 ? 9 : 12),
            ZoomMax = lvl <= 2 ? 10 : (lvl == 3 ? 13 : 18),
            Population = 35_000,
            AreaKm2 = 2.5,
            CurrencyCode = code.StartsWith("VN", StringComparison.OrdinalIgnoreCase) ? "VND" : "USD",
            Summary = Truncate(summary, 950)
        });
        return (1, 0);
    }

    private static string? ResolveKnowledgeBaseDirectory()
    {
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "KnowledgeBase"),
            Path.Combine(AppContext.BaseDirectory, "KnowledgeBase"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "KnowledgeBase"))
        };
        return candidates.FirstOrDefault(Directory.Exists);
    }

    private static IEnumerable<JsonElement> ExtractNamedArray(JsonElement root, params string[] keys)
    {
        if (root.ValueKind == JsonValueKind.Array && keys.Contains("dossiers"))
        {
            return root.EnumerateArray().ToList();
        }
        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var key in keys)
            {
                if (root.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.Array)
                {
                    return prop.EnumerateArray().ToList();
                }
            }
        }
        return Array.Empty<JsonElement>();
    }

    private static (string Source, string Url) ReadEvidence(JsonElement el)
    {
        string source = ReadStr(el, "evidenceSource", "EvidenceSource", "evidenceTitle", "sourceName");
        string url = ReadStr(el, "evidenceUrl", "EvidenceUrl", "url");

        foreach (var arrKey in new[] { "evidenceSources", "evidenceUrls" })
        {
            if (el.TryGetProperty(arrKey, out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in arr.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(url))
                    {
                        url = item.GetString()?.Trim() ?? string.Empty;
                    }
                    else if (item.ValueKind == JsonValueKind.Object)
                    {
                        if (string.IsNullOrWhiteSpace(url))
                            url = ReadStr(item, "url", "Url", "evidenceUrl");
                        if (string.IsNullOrWhiteSpace(source))
                            source = ReadStr(item, "organization", "title", "Title");
                    }
                }
            }
        }

        if (string.IsNullOrWhiteSpace(source)) source = "MacroFlow Knowledge Base";
        url = SanitizeHttpUrl(url, "https://www.worldbank.org/");
        return (source, url);
    }

    private static string SanitizeHttpUrl(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        var trimmed = raw.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
             uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            return trimmed;
        }
        return fallback;
    }

    private static string ReadStr(JsonElement el, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (el.TryGetProperty(k, out var val))
            {
                if (val.ValueKind == JsonValueKind.String)
                {
                    return val.GetString()?.Trim() ?? string.Empty;
                }
                if (val.ValueKind == JsonValueKind.Array)
                {
                    return string.Join(", ", val.EnumerateArray()
                        .Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() : x.ToString())
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                }
                if (val.ValueKind == JsonValueKind.Object)
                {
                    return string.Join("; ", val.EnumerateObject()
                        .Select(p => $"{p.Name}: {(p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString())}"));
                }
            }
        }
        return string.Empty;
    }

    private static int ReadInt(JsonElement el, int fallback, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (el.TryGetProperty(k, out var val) && val.ValueKind == JsonValueKind.Number && val.TryGetInt32(out int num))
            {
                return num;
            }
        }
        return fallback;
    }

    private static double ReadDouble(JsonElement el, double fallback, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (el.TryGetProperty(k, out var val) && val.ValueKind == JsonValueKind.Number && val.TryGetDouble(out double num))
            {
                return num;
            }
        }
        return fallback;
    }

    private static string NormalizeGeoCode(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "WORLD";
        var up = raw.Trim().ToUpperInvariant();
        if (up is "GLOBAL" or "WORLDWIDE" or "ALL") return "WORLD";
        if (up is "EU" or "EUROPE") return "DE";
        if (up is "ASEAN") return "REG-SEA";
        return up;
    }

    private static string FormatYearStr(int year) => year < 0 ? $"{Math.Abs(year)} TCN" : year.ToString();

    private static string InferSectorFromText(string text)
    {
        var low = text.ToLowerInvariant();
        if (low.Contains("ai") || low.Contains("chip") || low.Contains("bán dẫn") || low.Contains("in ấn")) return "SCIENCE";
        if (low.Contains("điện") || low.Contains("than") || low.Contains("carbon") || low.Contains("năng lượng")) return "ENERGY";
        if (low.Contains("y tế") || low.Contains("dược") || low.Contains("lão hóa")) return "HEALTHCARE";
        if (low.Contains("công nghiệp") || low.Contains("cơ khí") || low.Contains("robot")) return "INDUSTRY";
        if (low.Contains("cao tốc") || low.Contains("đô thị") || low.Contains("xây dựng")) return "CONSTRUCTION";
        if (low.Contains("nông nghiệp") || low.Contains("thủy lợi") || low.Contains("lúa")) return "AGRICULTURE";
        if (low.Contains("tài chính") || low.Contains("ngân hàng") || low.Contains("crypto") || low.Contains("tiền")) return "ECONOMY";
        return "SERVICES";
    }

    private static string InferPillarFromFileName(string filePath)
    {
        var name = Path.GetFileNameWithoutExtension(filePath).ToLowerInvariant();
        if (name.Contains("history") || name.Contains("cycle")) return "Lịch sử & Chu kỳ";
        if (name.Contains("finance") || name.Contains("web3")) return "Kinh tế & Tài chính";
        if (name.Contains("infra") || name.Contains("mfg")) return "Hạ tầng & Công nghiệp";
        if (name.Contains("deeptech") || name.Contains("ai")) return "Công nghệ & AI";
        if (name.Contains("services") || name.Contains("2036")) return "Dịch vụ & Tương lai 2036";
        if (name.Contains("vietnam") || name.Contains("asean")) return "Việt Nam & ASEAN";
        return "Kinh tế & Tài chính";
    }

    private static string Truncate(string input, int maxLen) =>
        input.Length <= maxLen ? input : input[..maxLen];
}
