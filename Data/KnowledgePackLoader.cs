using System.Text.Json;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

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
        var result = await LoadPacksWithDiagnosticsAsync(db, customDirectory, null, ct);
        return (result.Inserted, result.Updated, result.FilesSucceeded);
    }

    /// <summary>
    /// Đọc tất cả tệp *.json trong KnowledgeBase/, nạp idempotent vào DB và trả về thống kê kèm danh sách tệp lỗi.
    /// </summary>
    public static async Task<(int Inserted, int Updated, int FilesSucceeded, List<string> FailedFiles)> LoadPacksWithDiagnosticsAsync(
        AppDbContext db,
        string? customDirectory = null,
        ILogger? logger = null,
        CancellationToken ct = default)
    {
        var dir = customDirectory ?? ResolveKnowledgeBaseDirectory();
        if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
        {
            return (0, 0, 0, new List<string>());
        }

        var files = Directory.GetFiles(dir, "*.json", SearchOption.TopDirectoryOnly)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (files.Count == 0)
        {
            return (0, 0, 0, new List<string>());
        }

        int inserted = 0;
        int updated = 0;
        int filesSucceeded = 0;
        var failedFiles = new List<string>();

        Dictionary<(string Title, string GeoCode), EconomicKnowledgeDoc>? dossierMap = null;
        Dictionary<(string GeoCode, int FromYear, int ToYear, string FromIndustryName, string ToIndustryName), IndustryTransition>? transitionMap = null;
        Dictionary<string, EmergingIndustrySignal>? signalMap = null;
        Dictionary<string, GeoNode>? geoMap = null;

        foreach (var file in files)
        {
            try
            {
                if (dossierMap == null || transitionMap == null || signalMap == null || geoMap == null)
                {
                    dossierMap = (await db.EconomicKnowledgeDocs.ToListAsync(ct))
                        .GroupBy(x => (x.Title, x.GeoCode))
                        .ToDictionary(g => g.Key, g => g.First());
                    transitionMap = (await db.IndustryTransitions.ToListAsync(ct))
                        .GroupBy(x => (x.GeoCode, x.FromYear, x.ToYear, x.FromIndustryName, x.ToIndustryName))
                        .ToDictionary(g => g.Key, g => g.First());
                    signalMap = (await db.EmergingIndustrySignals.ToListAsync(ct))
                        .GroupBy(x => x.Name)
                        .ToDictionary(g => g.Key, g => g.First());
                    geoMap = (await db.GeoNodes.ToListAsync(ct))
                        .GroupBy(x => x.Code)
                        .ToDictionary(g => g.Key, g => g.First());
                }

                var jsonText = await File.ReadAllTextAsync(file, ct);
                using var doc = JsonDocument.Parse(jsonText);
                var root = doc.RootElement;
                string rootPillar = root.ValueKind == JsonValueKind.Object
                    ? ReadStr(root, "pillar", "Pillar", "domainPillar", "DomainPillar")
                    : string.Empty;
                if (string.IsNullOrWhiteSpace(rootPillar))
                {
                    rootPillar = InferPillarFromFileName(file);
                }

                int fileInserted = 0;
                int fileUpdated = 0;

                // 1. Nạp mảng dossiers[]
                foreach (var el in ExtractNamedArray(root, "dossiers", "Dossiers", "documents", "Documents"))
                {
                    var (ins, upd) = UpsertDossier(db, el, rootPillar, dossierMap);
                    fileInserted += ins;
                    fileUpdated += upd;
                }

                // 2. Nạp mảng transitions[] (chuyển đổi thay thế ngành từ Cổ đại -> 2036)
                foreach (var el in ExtractNamedArray(root, "transitions", "Transitions"))
                {
                    var (ins, upd) = UpsertTransition(db, el, transitionMap);
                    fileInserted += ins;
                    fileUpdated += upd;
                }

                // 3. Nạp mảng futureIndustries2036[] -> EmergingIndustrySignals
                foreach (var el in ExtractNamedArray(root, "futureIndustries2036", "FutureIndustries2036"))
                {
                    var (ins, upd) = UpsertFutureSignal(db, el, signalMap);
                    fileInserted += ins;
                    fileUpdated += upd;
                }

                // 4. Nạp mảng granularNodes[] -> GeoNodes
                foreach (var el in ExtractNamedArray(root, "granularNodes", "GranularNodes"))
                {
                    var (ins, upd) = UpsertGranularNode(db, el, geoMap);
                    fileInserted += ins;
                    fileUpdated += upd;
                }

                if (fileInserted > 0 || fileUpdated > 0)
                {
                    await db.SaveChangesAsync(ct);
                }

                inserted += fileInserted;
                updated += fileUpdated;
                filesSucceeded++;
            }
            catch (Exception ex)
            {
                // Xóa trạng thái lỗi khỏi ChangeTracker và làm mới bộ đệm ở tệp kế tiếp để tránh kẹt giao dịch
                db.ChangeTracker.Clear();
                dossierMap = null;
                transitionMap = null;
                signalMap = null;
                geoMap = null;

                var fileName = Path.GetFileName(file);
                failedFiles.Add(fileName);
                logger?.LogWarning(ex, "Không thể nạp gói tri thức JSON '{FileName}'.", fileName);
            }
        }

        return (inserted, updated, filesSucceeded, failedFiles);
    }

    private static (int Ins, int Upd) UpsertDossier(
        AppDbContext db,
        JsonElement el,
        string rootPillar,
        Dictionary<(string Title, string GeoCode), EconomicKnowledgeDoc> dossierMap)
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

        var geo = Truncate(NormalizeGeoCode(ReadStr(el, "geoCode", "GeoCode", "geoScope", "geoFocus", "region")), 60);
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
        var newPillar = Truncate(pillar, 110);
        var newEra = Truncate(era, 60);
        var newYearRange = Truncate(yearRange, 60);
        var newYear = yearEnd > 0 ? yearEnd : yearStart;
        var newSector = Truncate(sector, 30);
        var newNarrative = Truncate(narrative, 3900);
        var newDemand = Truncate(demand, 950);
        var newCapital = Truncate(capital, 950);
        var newPolicy = Truncate(policy, 950);
        var newGlobalTrend = Truncate(globalTrend, 950);
        var newAffected = Truncate(affected, 580);
        var newEmerging = Truncate(emerging, 780);
        var newSource = Truncate(source, 150);
        var newUrl = Truncate(url, 490);

        if (dossierMap.TryGetValue((normTitle, geo), out var existing))
        {
            bool changed =
                existing.DomainPillar != newPillar ||
                existing.Era != newEra ||
                existing.YearRange != newYearRange ||
                existing.Year != newYear ||
                existing.SectorCode != newSector ||
                existing.FullNarrative != newNarrative ||
                existing.DemandDrivers != newDemand ||
                existing.CapitalFlowMechanism != newCapital ||
                existing.PolicyContext != newPolicy ||
                existing.GlobalTrendSummary != newGlobalTrend ||
                existing.AffectedSubIndustries != newAffected ||
                existing.EmergingOpportunities != newEmerging ||
                existing.EvidenceSource != newSource ||
                existing.EvidenceUrl != newUrl;

            if (!changed) return (0, 0);

            existing.DomainPillar = newPillar;
            existing.Era = newEra;
            existing.YearRange = newYearRange;
            existing.Year = newYear;
            existing.SectorCode = newSector;
            existing.FullNarrative = newNarrative;
            existing.DemandDrivers = newDemand;
            existing.CapitalFlowMechanism = newCapital;
            existing.PolicyContext = newPolicy;
            existing.GlobalTrendSummary = newGlobalTrend;
            existing.AffectedSubIndustries = newAffected;
            existing.EmergingOpportunities = newEmerging;
            existing.EvidenceSource = newSource;
            existing.EvidenceUrl = newUrl;
            return (0, 1);
        }

        var created = new EconomicKnowledgeDoc
        {
            Title = normTitle,
            DomainPillar = newPillar,
            Era = newEra,
            YearRange = newYearRange,
            Year = newYear,
            GeoCode = geo,
            SectorCode = newSector,
            FullNarrative = newNarrative,
            DemandDrivers = newDemand,
            CapitalFlowMechanism = newCapital,
            PolicyContext = newPolicy,
            GlobalTrendSummary = newGlobalTrend,
            AffectedSubIndustries = newAffected,
            EmergingOpportunities = newEmerging,
            EvidenceSource = newSource,
            EvidenceUrl = newUrl
        };
        db.EconomicKnowledgeDocs.Add(created);
        dossierMap[(normTitle, geo)] = created;
        return (1, 0);
    }

    private static (int Ins, int Upd) UpsertTransition(
        AppDbContext db,
        JsonElement el,
        Dictionary<(string GeoCode, int FromYear, int ToYear, string FromIndustryName, string ToIndustryName), IndustryTransition> transitionMap)
    {
        if (el.ValueKind != JsonValueKind.Object) return (0, 0);

        var fromName = ReadStr(el, "fromIndustryName", "FromIndustryName", "fromIndustry", "FromIndustry");
        var toName = ReadStr(el, "toIndustryName", "ToIndustryName", "toIndustry", "ToIndustry");
        if (string.IsNullOrWhiteSpace(fromName) || string.IsNullOrWhiteSpace(toName)) return (0, 0);

        var geo = Truncate(NormalizeGeoCode(ReadStr(el, "geoCode", "GeoCode")), 60);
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
        var newFromSec = Truncate(fromSec, 30);
        var newToSec = Truncate(toSec, 30);
        var newSubType = Truncate(subType, 60);
        var newMech = Truncate(mech, 880);
        var newEvTitle = Truncate(evTitle, 230);
        var newEvUrl = Truncate(evUrl, 490);
        var newAdvice = Truncate(advice, 580);
        var newModernAnalog = Truncate(modernAnalog, 580);

        var key = (geo, fromYear, toYear, normFrom, normTo);
        if (transitionMap.TryGetValue(key, out var existing))
        {
            bool changed =
                existing.FromSectorCode != newFromSec ||
                existing.ToSectorCode != newToSec ||
                existing.SubstitutionType != newSubType ||
                Math.Abs(existing.CapitalShiftPct - capShift) > 0.001 ||
                Math.Abs(existing.WorkforceShiftPct - wfShift) > 0.001 ||
                existing.Mechanism != newMech ||
                existing.EvidenceTitle != newEvTitle ||
                existing.EvidenceUrl != newEvUrl ||
                existing.FutureActionAdvice != newAdvice ||
                existing.ModernAnalog != newModernAnalog;

            if (!changed) return (0, 0);

            existing.FromSectorCode = newFromSec;
            existing.ToSectorCode = newToSec;
            existing.SubstitutionType = newSubType;
            existing.CapitalShiftPct = capShift;
            existing.WorkforceShiftPct = wfShift;
            existing.Mechanism = newMech;
            existing.EvidenceTitle = newEvTitle;
            existing.EvidenceUrl = newEvUrl;
            existing.FutureActionAdvice = newAdvice;
            existing.ModernAnalog = newModernAnalog;
            return (0, 1);
        }

        var created = new IndustryTransition
        {
            GeoCode = geo,
            FromYear = fromYear,
            ToYear = toYear,
            FromSectorCode = newFromSec,
            FromSubIndustryCode = string.IsNullOrWhiteSpace(fromSub) ? null : Truncate(fromSub, 45),
            FromIndustryName = normFrom,
            ToSectorCode = newToSec,
            ToSubIndustryCode = string.IsNullOrWhiteSpace(toSub) ? null : Truncate(toSub, 45),
            ToIndustryName = normTo,
            SubstitutionType = newSubType,
            CapitalShiftPct = capShift,
            WorkforceShiftPct = wfShift,
            Mechanism = newMech,
            EvidenceTitle = newEvTitle,
            EvidenceUrl = newEvUrl,
            FutureActionAdvice = newAdvice,
            ModernAnalog = newModernAnalog
        };
        db.IndustryTransitions.Add(created);
        transitionMap[key] = created;
        return (1, 0);
    }

    private static (int Ins, int Upd) UpsertFutureSignal(
        AppDbContext db,
        JsonElement el,
        Dictionary<string, EmergingIndustrySignal> signalMap)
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

        var actionPath = Truncate(string.Join(" | ", new[] { r1, r3 }.Where(s => !string.IsNullOrWhiteSpace(s))), 680);
        var triggers = Truncate(JsonSerializer.Serialize(new[] { "2026–2036", replaces }.Where(s => !string.IsNullOrWhiteSpace(s))), 780);
        var newUrl = Truncate(url, 490);

        if (signalMap.TryGetValue(normName, out var existing))
        {
            bool changed =
                Math.Abs(existing.TenYearCagrPct - cagr) > 0.001 ||
                Math.Abs(existing.ConfidenceScore - score) > 0.001 ||
                existing.ActionablePath != actionPath ||
                existing.EvidenceUrl != newUrl;

            if (!changed) return (0, 0);

            existing.TenYearCagrPct = cagr;
            existing.ConfidenceScore = score;
            existing.ActionablePath = actionPath;
            existing.EvidenceUrl = newUrl;
            return (0, 1);
        }

        var created = new EmergingIndustrySignal
        {
            Name = normName,
            ParentSectorCode = Truncate(sector, 30),
            TriggerKeywordsJson = triggers,
            GeoCode = "WORLD",
            DetectedYear = 2026,
            MaturityStage = "Emerging",
            TenYearCagrPct = cagr,
            ConfidenceScore = score,
            ActionablePath = actionPath,
            EvidenceUrl = newUrl
        };
        db.EmergingIndustrySignals.Add(created);
        signalMap[normName] = created;
        return (1, 0);
    }

    private static (int Ins, int Upd) UpsertGranularNode(
        AppDbContext db,
        JsonElement el,
        Dictionary<string, GeoNode> geoMap)
    {
        if (el.ValueKind != JsonValueKind.Object) return (0, 0);
        var code = ReadStr(el, "code", "Code");
        var name = ReadStr(el, "name", "Name");
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) return (0, 0);

        var normCode = Truncate(code, 60);
        var summary = Truncate(ReadStr(el, "outlook2036", "serviceDriverNote", "administrativeNote2025"), 950);

        if (geoMap.TryGetValue(normCode, out var existing))
        {
            if (!string.IsNullOrWhiteSpace(summary) && existing.Summary != summary)
            {
                existing.Summary = summary;
                return (0, 1);
            }
            return (0, 0);
        }

        int lvl = ReadInt(el, 4, "level", "Level");
        var created = new GeoNode
        {
            Code = normCode,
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
            CurrencyCode = normCode.StartsWith("VN", StringComparison.OrdinalIgnoreCase) ? "VND" : "USD",
            Summary = summary
        };
        db.GeoNodes.Add(created);
        geoMap[normCode] = created;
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
        if (low.Contains("vận tải") || low.Contains("hàng hải") || low.Contains("air cargo") || low.Contains("đường sắt") || low.Contains("cảng biển") || low.Contains("logistics")) return "TRANSPORT";
        if (low.Contains("ai") || low.Contains("chip") || low.Contains("bán dẫn") || low.Contains("in ấn") || low.Contains("vệ tinh") || low.Contains("cáp quang")) return "SCIENCE";
        if (low.Contains("điện") || low.Contains("than") || low.Contains("carbon") || low.Contains("năng lượng") || low.Contains("hạt nhân") || low.Contains("hydro")) return "ENERGY";
        if (low.Contains("y tế") || low.Contains("dược") || low.Contains("lão hóa")) return "HEALTHCARE";
        if (low.Contains("công nghiệp") || low.Contains("cơ khí") || low.Contains("robot") || low.Contains("khoáng sản") || low.Contains("đất hiếm") || low.Contains("lithium")) return "INDUSTRY";
        if (low.Contains("cao tốc") || low.Contains("đô thị") || low.Contains("xây dựng")) return "CONSTRUCTION";
        if (low.Contains("nông nghiệp") || low.Contains("thủy lợi") || low.Contains("lúa") || low.Contains("nước sạch")) return "AGRICULTURE";
        if (low.Contains("tài chính") || low.Contains("ngân hàng") || low.Contains("crypto") || low.Contains("tiền") || low.Contains("thuế quan") || low.Contains("cbam") || low.Contains("lãi suất")) return "ECONOMY";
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
        if (name.Contains("transport") || name.Contains("maritime")) return "Vận tải & Logistics Hàng hải";
        if (name.Contains("geoeconomics") || name.Contains("cbam")) return "Địa kinh tế, Thuế quan & CBAM";
        if (name.Contains("monetary") || name.Contains("demographics")) return "Tiền tệ, Nợ công & Nhân khẩu học";
        if (name.Contains("minerals") || name.Contains("circular")) return "Khoáng sản, Không gian & Kinh tế Tuần hoàn";
        return "Kinh tế & Tài chính";
    }

    private static string Truncate(string input, int maxLen) =>
        input.Length <= maxLen ? input : input[..maxLen];
}
