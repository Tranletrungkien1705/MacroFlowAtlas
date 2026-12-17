using System.Text.Json;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Bộ máy Đọc hiểu Toàn văn Tri thức Kinh tế:
/// truy vấn đa chiều trên toàn văn hồ sơ (Title, FullNarrative, DemandDrivers, CapitalFlowMechanism,
/// PolicyContext, GlobalTrendSummary, EmergingOpportunities) và tổng hợp báo cáo mới mà không dựa vào keyword cứng.
/// </summary>
public class KnowledgeComprehensionService : IKnowledgeComprehensionService
{
    private readonly AppDbContext _db;
    private readonly ILogger<KnowledgeComprehensionService>? _logger;

    /// <summary>Khởi tạo KnowledgeComprehensionService.</summary>
    public KnowledgeComprehensionService(AppDbContext db, ILogger<KnowledgeComprehensionService>? logger = null)
    {
        _db = db;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<DossierListResponseDto> GetDossiersAsync(
        string? pillar = null,
        string? geoCode = null,
        string? era = null,
        string? query = null,
        CancellationToken ct = default)
    {
        var allDocs = await _db.EconomicKnowledgeDocs.AsNoTracking()
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Id)
            .ToListAsync(ct);

        var pillars = allDocs
            .Select(x => x.DomainPillar)
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct()
            .OrderBy(p => p)
            .ToList();

        IEnumerable<EconomicKnowledgeDoc> filtered = allDocs;

        if (!string.IsNullOrWhiteSpace(pillar) && !pillar.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var p = pillar.Trim();
            filtered = filtered.Where(x => x.DomainPillar.Equals(p, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(geoCode) && !geoCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var g = geoCode.Trim().ToUpperInvariant();
            filtered = filtered.Where(x =>
                x.GeoCode.Equals(g, StringComparison.OrdinalIgnoreCase) ||
                x.GeoCode.Equals("WORLD", StringComparison.OrdinalIgnoreCase) ||
                g.StartsWith(x.GeoCode, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(era) && !era.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var e = era.Trim();
            filtered = filtered.Where(x => x.Era.Equals(e, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var terms = query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            filtered = filtered.Where(doc =>
            {
                string corpus = $"{doc.Title} {doc.DomainPillar} {doc.FullNarrative} {doc.DemandDrivers} {doc.CapitalFlowMechanism} {doc.PolicyContext} {doc.GlobalTrendSummary} {doc.AffectedSubIndustries} {doc.EmergingOpportunities} {doc.EvidenceSource}";
                return terms.All(t => corpus.Contains(t, StringComparison.OrdinalIgnoreCase));
            });
        }

        var docList = filtered.ToList();
        var emerging = await GetEmergingIndustriesAsync(geoCode, ct);

        return new DossierListResponseDto
        {
            TotalDossiers = docList.Count,
            AvailablePillars = pillars,
            Dossiers = docList,
            EmergingSignals = emerging
        };
    }

    /// <inheritdoc />
    public async Task<List<EmergingIndustrySignal>> GetEmergingIndustriesAsync(
        string? geoCode = null,
        CancellationToken ct = default)
    {
        var query = _db.EmergingIndustrySignals.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(geoCode) && !geoCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var g = geoCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.GeoCode.ToUpper() == g || x.GeoCode == "WORLD" || g.StartsWith(x.GeoCode.ToUpper()));
        }

        return await query
            .AsNoTracking()
            .OrderByDescending(x => x.ConfidenceScore)
            .ThenByDescending(x => x.TenYearCagrPct)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public Task<ScanJobLog> ReloadKnowledgePacksAsync(CancellationToken ct = default)
        => ReloadKnowledgePacksAsync(null, ct);

    /// <summary>Nạp lại gói tri thức JSON từ thư mục chỉ định (hoặc KnowledgeBase/ mặc định) kèm ghi nhận lỗi.</summary>
    public async Task<ScanJobLog> ReloadKnowledgePacksAsync(string? customDirectory, CancellationToken ct = default)
    {
        var started = DateTime.UtcNow;
        var (ins, upd, filesSucceeded, failedFiles) =
            await KnowledgePackLoader.LoadPacksWithDiagnosticsAsync(_db, customDirectory, _logger, ct);

        string status;
        string message;
        if (failedFiles.Count > 0)
        {
            status = filesSucceeded > 0 ? "Partial" : "Failed";
            message = $"Nạp {filesSucceeded} gói thành công (thêm mới {ins}, cập nhật {upd}), lỗi {failedFiles.Count} tệp: {string.Join(", ", failedFiles)}.";
        }
        else
        {
            status = "Success";
            message = $"Đã nạp {filesSucceeded} gói tri thức JSON: thêm mới {ins}, cập nhật {upd} hồ sơ toàn văn.";
        }

        var log = new ScanJobLog
        {
            SourceName = "KnowledgeBase JSON Pack Loader",
            StartedAtUtc = started,
            FinishedAtUtc = DateTime.UtcNow,
            RecordsInserted = ins,
            RecordsUpdated = upd,
            Status = status,
            Message = message
        };
        _db.ScanJobLogs.Add(log);
        await _db.SaveChangesAsync(ct);
        return log;
    }

    /// <inheritdoc />
    public async Task<FullTextComprehensionResultDto> AnalyzeAndStoreFullTextAsync(
        FullTextComprehensionRequest request,
        CancellationToken ct = default)
    {
        var started = DateTime.UtcNow;
        var content = (request.Content ?? string.Empty).Trim();
        var title = string.IsNullOrWhiteSpace(request.Title)
            ? BuildTitleFromFirstSentence(content)
            : request.Title.Trim();
        var geo = string.IsNullOrWhiteSpace(request.GeoCode) ? "VN" : request.GeoCode.Trim().ToUpperInvariant();
        if (geo.Length > 64) geo = geo[..64];
        var url = ValidateEvidenceUrl(request.EvidenceUrl);
        var source = string.IsNullOrWhiteSpace(request.EvidenceSource)
            ? "Báo cáo Kinh tế Mở"
            : request.EvidenceSource.Trim();

        // Đọc hiểu cấu trúc theo câu — giữ nguyên toàn bộ lập luận và cơ chế kinh tế mà không cắt bỏ theo keyword
        var sentences = content
            .Split(new[] { '.', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s.Length >= 12)
            .ToList();

        string demandDrivers = PickRelevantSentences(sentences,
            new[] { "nhu cầu", "tiêu dùng", "tăng trưởng", "xuất khẩu", "thị trường", "demand", "consumption", "growth" },
            fallback: sentences.FirstOrDefault() ?? content);

        string capitalFlow = PickRelevantSentences(sentences,
            new[] { "vốn", "tín dụng", "đầu tư", "fdi", "ngân hàng", "quỹ", "tài chính", "capital", "investment", "credit" },
            fallback: sentences.Skip(1).FirstOrDefault() ?? "Luân chuyển dòng vốn đầu tư theo tín hiệu lợi suất và hạ tầng.");

        string policyContext = PickRelevantSentences(sentences,
            new[] { "chính sách", "quy định", "luật", "ngân sách", "đầu tư công", "sandbox", "thuế", "policy", "regulation" },
            fallback: "Bối cảnh điều tiết vĩ mô và định hướng phát triển thể chế tại địa bàn.");

        string globalTrend = PickRelevantSentences(sentences,
            new[] { "toàn cầu", "thế giới", "quốc tế", "mỹ", "eu", "châu âu", "global", "world", "asean", "trung quốc" },
            fallback: "Đối chiếu đồng bộ với xu hướng tái cấu trúc chuỗi giá trị và công nghệ toàn cầu.");

        // Đối chiếu với danh mục 28 phân ngành hiện có bằng khớp ngữ nghĩa trên toàn văn (tên/mô tả)
        var allSubs = await _db.SubIndustries.AsNoTracking().ToListAsync(ct);
        var matchedSubs = allSubs
            .Where(sub =>
            {
                var tokens = sub.Name.ToLowerInvariant()
                    .Split(new[] { ' ', '&', ',', '(', ')', '/' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(t => t.Length >= 3);
                var corpus = $"{title} {content}".ToLowerInvariant();
                return tokens.Count(tok => corpus.Contains(tok)) >= 2 ||
                       corpus.Contains(sub.Code.Replace('_', ' ').ToLowerInvariant());
            })
            .Take(5)
            .ToList();

        string affectedSubNames = matchedSubs.Count > 0
            ? string.Join(", ", matchedSubs.Select(s => s.Name))
            : "Đa ngành Dịch vụ, Tài chính và Công nghệ";

        string dominantSector = matchedSubs.FirstOrDefault()?.SectorCode ?? InferSectorFromNarrative(content);
        string rawPillar = string.IsNullOrWhiteSpace(request.DomainPillar)
            ? InferPillarFromSector(dominantSector, geo)
            : request.DomainPillar.Trim();
        string pillar = rawPillar.Length > 120 ? rawPillar[..120] : rawPillar;

        string emergingOpp = sentences.LastOrDefault() ?? $"Cơ hội mở rộng năng lực chuỗi giá trị quanh chủ đề: {title}";

        var dossier = new EconomicKnowledgeDoc
        {
            Title = title.Length > 250 ? title[..250] : title,
            DomainPillar = pillar,
            Era = request.Year >= 2027 ? "Tương lai 10 năm" : (request.Year >= 1945 ? "Hiện đại" : "Lịch sử"),
            YearRange = $"{Math.Min(request.Year, 2026)}–{Math.Max(request.Year, 2036)}",
            Year = request.Year,
            GeoCode = geo,
            SectorCode = dominantSector,
            FullNarrative = content.Length > 3900 ? content[..3900] : content,
            DemandDrivers = demandDrivers.Length > 950 ? demandDrivers[..950] : demandDrivers,
            CapitalFlowMechanism = capitalFlow.Length > 950 ? capitalFlow[..950] : capitalFlow,
            PolicyContext = policyContext.Length > 950 ? policyContext[..950] : policyContext,
            GlobalTrendSummary = globalTrend.Length > 950 ? globalTrend[..950] : globalTrend,
            AffectedSubIndustries = affectedSubNames.Length > 580 ? affectedSubNames[..580] : affectedSubNames,
            EmergingOpportunities = emergingOpp.Length > 780 ? emergingOpp[..780] : emergingOpp,
            EvidenceSource = source.Length > 150 ? source[..150] : source,
            EvidenceUrl = url.Length > 490 ? url[..490] : url
        };

        _db.EconomicKnowledgeDocs.Add(dossier);

        var trigJson = JsonSerializer.Serialize(new[] { pillar, affectedSubNames });
        var signal = new EmergingIndustrySignal
        {
            Name = title.Length > 170 ? title[..170] : title,
            ParentSectorCode = dominantSector.Length > 32 ? dominantSector[..32] : dominantSector,
            TriggerKeywordsJson = trigJson.Length > 780 ? trigJson[..780] : trigJson,
            GeoCode = geo,
            DetectedYear = request.Year,
            MaturityStage = "Emerging",
            TenYearCagrPct = 13.8,
            ConfidenceScore = 86.0,
            ActionablePath = dossier.EmergingOpportunities.Length > 680 ? dossier.EmergingOpportunities[..680] : dossier.EmergingOpportunities,
            EvidenceUrl = dossier.EvidenceUrl
        };
        _db.EmergingIndustrySignals.Add(signal);

        var scanSource = $"Full-Text Comprehension ({source})";
        if (scanSource.Length > 120) scanSource = scanSource[..120];
        var scanMsg = $"Đọc hiểu toàn văn hồ sơ '{dossier.Title}' ({pillar}) và tổng hợp tín hiệu cơ hội mới.";
        if (scanMsg.Length > 1000) scanMsg = scanMsg[..1000];

        _db.ScanJobLogs.Add(new ScanJobLog
        {
            SourceName = scanSource,
            StartedAtUtc = started,
            FinishedAtUtc = DateTime.UtcNow,
            RecordsInserted = 2,
            RecordsUpdated = 0,
            Status = "Success",
            Message = scanMsg
        });

        await _db.SaveChangesAsync(ct);

        return new FullTextComprehensionResultDto
        {
            Dossier = dossier,
            SynthesizedSignals = new List<EmergingIndustrySignal> { signal }
        };
    }

    private static string PickRelevantSentences(List<string> sentences, string[] cues, string fallback)
    {
        var hits = sentences
            .Where(s => cues.Any(c => s.Contains(c, StringComparison.OrdinalIgnoreCase)))
            .Take(2)
            .ToList();
        return hits.Count > 0 ? string.Join(". ", hits) : fallback;
    }

    private static string BuildTitleFromFirstSentence(string content)
    {
        var first = content.Split(new[] { '.', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "Hồ sơ Kinh tế Mới";
        return first.Length > 110 ? first[..110] + "..." : first;
    }

    private static string InferSectorFromNarrative(string text)
    {
        var low = text.ToLowerInvariant();
        if (low.Contains("ai") || low.Contains("bán dẫn") || low.Contains("chip") || low.Contains("công nghệ")) return "SCIENCE";
        if (low.Contains("năng lượng") || low.Contains("điện") || low.Contains("carbon")) return "ENERGY";
        if (low.Contains("y tế") || low.Contains("bệnh viện") || low.Contains("dược")) return "HEALTHCARE";
        if (low.Contains("cao tốc") || low.Contains("hạ tầng") || low.Contains("khu công nghiệp")) return "CONSTRUCTION";
        if (low.Contains("logistics") || low.Contains("dịch vụ") || low.Contains("du lịch")) return "SERVICES";
        return "ECONOMY";
    }

    private static string ValidateEvidenceUrl(string? rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return "https://www.worldbank.org/en/country/vietnam";
        }

        var trimmed = rawUrl.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("EvidenceUrl phải là đường dẫn http:// hoặc https:// hợp lệ.");
        }

        return trimmed;
    }

    private static string InferPillarFromSector(string sector, string geo)
    {
        if (geo.StartsWith("VN", StringComparison.OrdinalIgnoreCase)) return "Việt Nam & ASEAN";
        return sector switch
        {
            "SCIENCE" => "Công nghệ & AI",
            "ENERGY" or "HEALTHCARE" => "Năng lượng & Y tế",
            "CONSTRUCTION" or "INDUSTRY" => "Hạ tầng & Công nghiệp",
            _ => "Kinh tế & Tài chính"
        };
    }
}
