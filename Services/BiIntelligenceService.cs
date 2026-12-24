using System.Text.Json;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

public enum SnapshotLookupStatus
{
    Valid = 0,
    InvalidToken = 1,
    Expired = 2,
    NotFound = 3
}

/// <summary>
/// Dịch vụ BI Operations: Scheduled Pulses, Threshold Alert Rules, Cross-Filter Drilldown &amp; HMAC Snapshots.
/// </summary>
public sealed class BiIntelligenceService
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _db;
    private readonly MacroWatchlistService _watchlist;
    private readonly PublicSnapshotToken _tokenSigner;

    public BiIntelligenceService(
        AppDbContext db,
        MacroWatchlistService watchlist,
        PublicSnapshotToken? tokenSigner = null)
    {
        _db = db;
        _watchlist = watchlist;
        _tokenSigner = tokenSigner ?? new PublicSnapshotToken();
    }

    // ---------------------------------------------------------------------
    // 1. SCHEDULED PULSES & DIGESTS
    // ---------------------------------------------------------------------

    public async Task<BiPulsesOverviewDto> GetPulsesOverviewAsync(CancellationToken ct = default)
    {
        var subs = await _db.ReportPulseSubscriptions
            .AsNoTracking()
            .OrderByDescending(s => s.IsEnabled)
            .ThenBy(s => s.Id)
            .ToListAsync(ct);

        var digests = await _db.ScheduledDigests
            .AsNoTracking()
            .OrderByDescending(d => d.GeneratedAtUtc)
            .ThenByDescending(d => d.Id)
            .Take(30)
            .ToListAsync(ct);

        var liveDigest = await _watchlist.BuildPulseDigestAsync(ct);

        return new BiPulsesOverviewDto
        {
            Subscriptions = subs,
            RecentDigests = digests,
            LiveDigest = liveDigest
        };
    }

    public async Task<ReportPulseSubscription> CreatePulseAsync(UpsertPulseSubscriptionRequest req, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var schedule = PulseSchedule.Resolve(req.Frequency, now);
        var code = string.IsNullOrWhiteSpace(req.Code)
            ? $"PULSE-{now:yyyyMMddHHmmss}"
            : req.Code.Trim().ToUpperInvariant();

        if (await _db.ReportPulseSubscriptions.AsNoTracking().AnyAsync(s => s.Code == code, ct))
        {
            throw new InvalidOperationException($"Mã đăng ký Pulse '{code}' đã tồn tại.");
        }

        var sub = new ReportPulseSubscription
        {
            Code = code,
            Name = req.Name.Trim(),
            Channel = NormalizeChannel(req.Channel),
            Recipient = req.Recipient.Trim(),
            Frequency = schedule.Frequency,
            CronExpression = schedule.CronExpression,
            Timezone = schedule.Timezone,
            GeoScope = string.IsNullOrWhiteSpace(req.GeoScope) ? "VN" : req.GeoScope.Trim().ToUpperInvariant(),
            IncludedMetricsCsv = string.IsNullOrWhiteSpace(req.IncludedMetricsCsv)
                ? "USD/VND,CNY/VND,BRENT_OIL,FREIGHT_TEU"
                : req.IncludedMetricsCsv.Trim(),
            IsEnabled = req.IsEnabled,
            NextRunAtUtc = schedule.NextRunAtUtc,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _db.ReportPulseSubscriptions.Add(sub);
        await _db.SaveChangesAsync(ct);
        return sub;
    }

    public async Task<ReportPulseSubscription?> UpdatePulseAsync(int id, UpsertPulseSubscriptionRequest req, CancellationToken ct = default)
    {
        var sub = await _db.ReportPulseSubscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub == null) return null;

        var now = DateTime.UtcNow;
        var schedule = PulseSchedule.Resolve(req.Frequency, now);

        sub.Name = req.Name.Trim();
        sub.Channel = NormalizeChannel(req.Channel);
        sub.Recipient = req.Recipient.Trim();
        sub.Frequency = schedule.Frequency;
        sub.CronExpression = schedule.CronExpression;
        sub.Timezone = schedule.Timezone;
        sub.GeoScope = string.IsNullOrWhiteSpace(req.GeoScope) ? sub.GeoScope : req.GeoScope.Trim().ToUpperInvariant();
        sub.IncludedMetricsCsv = string.IsNullOrWhiteSpace(req.IncludedMetricsCsv)
            ? sub.IncludedMetricsCsv
            : req.IncludedMetricsCsv.Trim();
        sub.IsEnabled = req.IsEnabled;
        sub.NextRunAtUtc = schedule.NextRunAtUtc;
        sub.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);
        return sub;
    }

    public async Task<bool> DeletePulseAsync(int id, CancellationToken ct = default)
    {
        var sub = await _db.ReportPulseSubscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub == null) return false;
        _db.ReportPulseSubscriptions.Remove(sub);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<PulseSendTestResponse?> DispatchPulseDigestAsync(int subscriptionId, bool isTest, CancellationToken ct = default)
    {
        var sub = await _db.ReportPulseSubscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId, ct);
        if (sub == null) return null;

        var now = DateTime.UtcNow;
        var liveDigest = await _watchlist.BuildPulseDigestAsync(ct);
        var metricSet = sub.IncludedMetricsCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var pickedMetrics = liveDigest.Telemetry
            .Where(t => metricSet.Count == 0 || metricSet.Contains(t.Code))
            .ToList();

        var metricsBrief = string.Join(" · ", pickedMetrics.Take(4).Select(m => $"{m.Code}: {m.CurrentValue:N2} {m.Unit}"));
        var headline = isTest
            ? $"[KIỂM THỬ] {sub.Name} ({sub.Channel}) — {liveDigest.UnacknowledgedAlerts} cảnh báo mở"
            : $"{sub.Name} — {liveDigest.UnacknowledgedAlerts} cảnh báo mở ({liveDigest.CriticalUnacknowledged} Critical)";

        var summary = $"Phạm vi: {sub.GeoScope} · Lịch: {sub.CronExpression} ({sub.Timezone}). Chỉ báo chính: {metricsBrief}. " +
                      $"Quy tắc đang bật: {liveDigest.EnabledRules}/{liveDigest.TotalRules}.";

        var snapshotPayload = new
        {
            sub.Code,
            sub.GeoScope,
            generatedAtUtc = now,
            metrics = pickedMetrics,
            recentCriticalAlerts = liveDigest.RecentCriticalAlerts.Select(a => new
            {
                a.Id,
                a.RuleCode,
                a.AssetOrMetricCode,
                a.MeasuredValue,
                a.ThresholdValue,
                a.Severity,
                a.Message
            })
        };

        var digest = new ScheduledDigest
        {
            SubscriptionId = sub.Id,
            SubscriptionCode = sub.Code,
            SubscriptionName = sub.Name,
            Channel = sub.Channel,
            Recipient = sub.Recipient,
            GeoScope = sub.GeoScope,
            DigestHeadline = headline.Length > 315 ? headline[..315] : headline,
            SummaryText = summary.Length > 1990 ? summary[..1990] : summary,
            TriggeredAlertsCount = liveDigest.UnacknowledgedAlerts,
            SnapshotJson = JsonSerializer.Serialize(snapshotPayload, JsonOpts),
            DeliveryStatus = isTest ? "TestSent" : sub.Channel == "InApp" ? "Sent" : "Queued", // shortcut: chỉ kênh trong app là phát thật, đổi khi nối kênh Email/Telegram/Webhook
            IsTest = isTest,
            GeneratedAtUtc = now
        };

        sub.LastSentAtUtc = now;
        if (!isTest)
        {
            sub.NextRunAtUtc = PulseSchedule.Resolve(sub.Frequency, now).NextRunAtUtc;
        }
        sub.UpdatedAtUtc = now;

        _db.ScheduledDigests.Add(digest);
        await _db.SaveChangesAsync(ct);

        return new PulseSendTestResponse
        {
            Subscription = sub,
            Digest = digest,
            Message = isTest
                ? sub.Channel == "InApp" ? "Đã phát bản tin kiểm thử trong ứng dụng." : $"Đã tạo bản tin kiểm thử trong ứng dụng. Kênh {sub.Channel} chưa được nối nên chưa gửi tới {sub.Recipient}."
                : $"Đã phát bản tin định kỳ '{sub.Name}'."
        };
    }

    public async Task<List<ScheduledDigest>> GetRecentDigestsAsync(int take = 30, CancellationToken ct = default)
    {
        var safeTake = Math.Clamp(take, 1, 100);
        return await _db.ScheduledDigests
            .AsNoTracking()
            .OrderByDescending(d => d.GeneratedAtUtc)
            .ThenByDescending(d => d.Id)
            .Take(safeTake)
            .ToListAsync(ct);
    }

    // ---------------------------------------------------------------------
    // 2. THRESHOLD ALERT RULES & HISTORY (/api/v1/bi/alert-rules)
    // ---------------------------------------------------------------------

    public async Task<MacroPagedResponseDto<ThresholdAlertRule>> GetThresholdAlertRulesAsync(
        string? q = null,
        string? category = null,
        bool? enabled = null,
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default)
    {
        var paged = await _watchlist.GetRulesPagedAsync(q, category, enabled, page, pageSize, ct);
        return new MacroPagedResponseDto<ThresholdAlertRule>
        {
            Items = paged.Items.Select(MapRule).ToList(),
            TotalCount = paged.TotalCount,
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalPages = paged.TotalPages
        };
    }

    public async Task<ThresholdAlertRule> CreateThresholdAlertRuleAsync(UpsertThresholdAlertRuleRequest req, CancellationToken ct = default)
    {
        var created = await _watchlist.CreateRuleAsync(req, ct);
        return MapRule(created);
    }

    public async Task<ThresholdAlertRule?> UpdateThresholdAlertRuleAsync(int id, UpsertThresholdAlertRuleRequest req, CancellationToken ct = default)
    {
        var updated = await _watchlist.UpdateRuleAsync(id, req, ct);
        return updated == null ? null : MapRule(updated);
    }

    public Task<MacroPagedResponseDto<MacroTriggeredAlert>> GetAlertHistoryAsync(int page = 1, int pageSize = 15, CancellationToken ct = default)
        => _watchlist.GetTriggeredAlertsPagedAsync(page, pageSize, ct);

    private static ThresholdAlertRule MapRule(MacroWatchAlertRule r) => new()
    {
        Id = r.Id,
        RuleCode = r.RuleCode,
        RuleName = r.RuleName,
        AssetOrMetricCode = r.AssetOrMetricCode,
        Category = r.Category,
        Comparator = r.Comparator,
        ThresholdValue = r.ThresholdValue,
        Unit = r.Unit,
        Severity = r.Severity,
        IsEnabled = r.IsEnabled,
        LastEvaluatedValue = r.LastEvaluatedValue,
        LastTriggeredAtUtc = r.LastTriggeredAtUtc,
        Notes = r.Notes,
        CreatedAtUtc = r.CreatedAtUtc
    };

    // ---------------------------------------------------------------------
    // 3. CROSS-FILTER DRILLDOWN (GET /api/v1/bi/drilldown)
    // ---------------------------------------------------------------------

    public async Task<DrilldownResultDto> ExecuteDrilldownAsync(DrilldownQuery query, CancellationToken ct = default)
    {
        var metric = (query.Metric ?? "flow_volume").Trim().ToLowerInvariant();
        var dimension = (query.Dimension ?? "sector").Trim().ToLowerInvariant();
        var value = (query.Value ?? string.Empty).Trim();
        var year = query.Year == 0 ? 2026 : query.Year;
        var geo = string.IsNullOrWhiteSpace(query.GeoCode) ? null : query.GeoCode.Trim().ToUpperInvariant();

        var result = new DrilldownResultDto
        {
            Query = new DrilldownQuery
            {
                Metric = metric,
                Dimension = dimension,
                Value = value,
                Year = year,
                GeoCode = geo,
                Scenario = query.Scenario ?? "baseline"
            },
            Breadcrumb = new List<CrossFilter>
            {
                new() { Dimension = "year", Value = year.ToString(), Label = $"Năm {year}", SourceChart = "timeline" }
            }
        };

        if (!string.IsNullOrWhiteSpace(geo) && !geo.Equals("WORLD", StringComparison.OrdinalIgnoreCase))
        {
            result.Breadcrumb.Add(new CrossFilter { Dimension = "geo", Value = geo, Label = $"Địa bàn {geo}", SourceChart = "geo" });
        }

        if (!string.IsNullOrWhiteSpace(value))
        {
            result.Breadcrumb.Add(new CrossFilter
            {
                Dimension = dimension,
                Value = value,
                Label = $"{dimension.ToUpperInvariant()}: {value}",
                SourceChart = "drilldown"
            });
        }

        if (metric is "margin" or "cagr" or "products" || dimension is "verdict" or "era")
        {
            var prodQuery = _db.EconomicProducts.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(value))
            {
                var upperVal = value.ToUpperInvariant();
                prodQuery = dimension switch
                {
                    "sector" => prodQuery.Where(p => p.SectorCode == upperVal),
                    "subindustry" => prodQuery.Where(p => p.SubIndustryCode == upperVal),
                    "verdict" => prodQuery.Where(p => p.InvestmentVerdict == value),
                    "era" => prodQuery.Where(p => p.EraTag == value),
                    "geo" => prodQuery.Where(p => p.PrimaryRegions.Contains(upperVal)),
                    _ => prodQuery
                };
            }
            if (!string.IsNullOrWhiteSpace(geo) && !geo.Equals("WORLD", StringComparison.OrdinalIgnoreCase) && dimension != "geo")
            {
                prodQuery = prodQuery.Where(p => p.PrimaryRegions.Contains(geo) || p.PrimaryRegions.Contains("WORLD"));
            }

            var products = await prodQuery
                .OrderByDescending(p => metric == "margin" ? p.GrossMarginPct : p.Cagr2026To2036Pct)
                .Take(40)
                .ToListAsync(ct);

            result.TitleVi = $"Phân rã Sản phẩm & Chuỗi Giá trị ({dimension}: {(string.IsNullOrWhiteSpace(value) ? "Tất cả" : value)})";
            result.Columns = new List<string> { "Mã SP", "Sản phẩm", "Ngành", "Quy mô ($B)", "Biên LN / CAGR", "Khuyến nghị", "Cơ hội" };
            result.AggregateUnit = metric == "margin" ? "% Biên LN TB" : "% CAGR TB";
            result.AggregateValue = products.Count > 0
                ? Math.Round(products.Average(p => metric == "margin" ? p.GrossMarginPct : p.Cagr2026To2036Pct), 2)
                : 0;
            result.Rows = products.Select(p => new DrilldownRowDto
            {
                Key = p.Code,
                Label = p.NameVi,
                Category = $"{p.SectorCode} · {p.SubIndustryCode}",
                PrimaryValue = Math.Round(p.MarketSizeUsdBn, 2),
                SecondaryValue = Math.Round(metric == "margin" ? p.GrossMarginPct : p.Cagr2026To2036Pct, 2),
                Unit = metric == "margin" ? "% Biên LN" : "% CAGR",
                Status = p.InvestmentVerdict,
                DetailNote = p.ActionableOpportunityVi
            }).ToList();
            result.TotalCount = result.Rows.Count;
            result.RelatedDimensions = new List<CrossFilter>
            {
                new() { Dimension = "sector", Value = "SCIENCE", Label = "Khoa học & Bán dẫn", SourceChart = "drilldown" },
                new() { Dimension = "sector", Value = "SERVICES", Label = "Dịch vụ & AI", SourceChart = "drilldown" },
                new() { Dimension = "verdict", Value = "ĐẦU TƯ MẠNH", Label = "Nhóm Đầu tư mạnh", SourceChart = "drilldown" }
            };
            return result;
        }

        if (metric is "gdp" or "growth" || dimension is "sector_metric")
        {
            var anchorYear = await ResolveClosestMetricYearAsync(year, ct);
            var metricsQuery = _db.SectorAnnualMetrics.AsNoTracking().Where(m => m.Year == anchorYear);
            if (!string.IsNullOrWhiteSpace(geo) && dimension != "geo")
            {
                metricsQuery = metricsQuery.Where(m => m.GeoCode == geo);
            }
            if (!string.IsNullOrWhiteSpace(value))
            {
                var upperVal = value.ToUpperInvariant();
                metricsQuery = dimension switch
                {
                    "sector" => metricsQuery.Where(m => m.SectorCode == upperVal),
                    "geo" => metricsQuery.Where(m => m.GeoCode == upperVal),
                    _ => metricsQuery
                };
            }

            var sectorNames = await _db.Sectors.AsNoTracking().ToDictionaryAsync(s => s.Code, s => s.Name, StringComparer.OrdinalIgnoreCase, ct);
            var rows = await metricsQuery
                .OrderByDescending(m => metric == "growth" ? m.GrowthRatePct : m.GdpBillionUsd)
                .Take(45)
                .ToListAsync(ct);

            result.TitleVi = $"Phân rã Cơ cấu Ngành ({(string.IsNullOrWhiteSpace(value) ? "Toàn bộ" : value)} · Mốc {anchorYear})";
            result.Columns = new List<string> { "Địa bàn", "Ngành", "Quy mô GDP ($B)", "Tăng trưởng (%)", "Tỷ trọng", "Diễn giải" };
            result.AggregateUnit = metric == "growth" ? "% Tăng trưởng TB" : "USD Tỷ";
            result.AggregateValue = rows.Count == 0
                ? 0
                : Math.Round(metric == "growth" ? rows.Average(r => r.GrowthRatePct) : rows.Sum(r => r.GdpBillionUsd), 2);
            result.Rows = rows.Select(m => new DrilldownRowDto
            {
                Key = $"{m.GeoCode}:{m.SectorCode}",
                Label = $"{m.GeoCode} · {(sectorNames.TryGetValue(m.SectorCode, out var sName) ? sName : m.SectorCode)}",
                Category = m.SectorCode,
                PrimaryValue = Math.Round(m.GdpBillionUsd, 2),
                SecondaryValue = Math.Round(m.GrowthRatePct, 2),
                Unit = "% YoY",
                Status = $"Chỉ số {m.IndexValue:N0} · LĐ {m.EmploymentSharePct:N1}%",
                DetailNote = m.SourceNote
            }).ToList();
            result.TotalCount = result.Rows.Count;
            result.RelatedDimensions = new List<CrossFilter>
            {
                new() { Dimension = "geo", Value = "VN", Label = "Việt Nam (VN)", SourceChart = "drilldown" },
                new() { Dimension = "geo", Value = "US", Label = "Hoa Kỳ (US)", SourceChart = "drilldown" },
                new() { Dimension = "sector", Value = "SERVICES", Label = "Ngành Dịch vụ", SourceChart = "drilldown" }
            };
            return result;
        }

        // Default: flow_volume / corridor drilldown on SectorFlowEdges
        var flowYear = await ResolveClosestFlowYearAsync(year, ct);
        var edgeQuery = _db.SectorFlowEdges.AsNoTracking().Where(e => e.Year == flowYear);
        if (!string.IsNullOrWhiteSpace(value))
        {
            var upperVal = value.ToUpperInvariant();
            edgeQuery = dimension switch
            {
                "sector" => edgeQuery.Where(e => e.SectorCode == upperVal),
                "subindustry" => edgeQuery.Where(e => e.SubIndustryCode == upperVal),
                "geo" => edgeQuery.Where(e => e.SourceGeoCode == upperVal || e.TargetGeoCode == upperVal),
                "corridor" when upperVal.Contains("->") => FilterCorridorPair(edgeQuery, upperVal),
                "corridor" => edgeQuery.Where(e => e.SourceGeoCode == upperVal || e.TargetGeoCode == upperVal),
                _ => edgeQuery
            };
        }
        if (!string.IsNullOrWhiteSpace(geo) && !geo.Equals("WORLD", StringComparison.OrdinalIgnoreCase) && dimension != "geo")
        {
            edgeQuery = edgeQuery.Where(e => e.SourceGeoCode == geo || e.TargetGeoCode == geo);
        }

        var edges = await edgeQuery
            .OrderByDescending(e => e.VolumeBillionUsd)
            .Take(45)
            .ToListAsync(ct);

        result.TitleVi = $"Phân rã Hành lang Dòng vốn ({dimension}: {(string.IsNullOrWhiteSpace(value) ? "Toàn cầu" : value)} · {flowYear})";
        result.Columns = new List<string> { "Tuyến", "Ngành", "Quy mô ($B)", "Tăng trưởng (%)", "Cường độ", "Nhận định" };
        result.AggregateUnit = "USD Tỷ";
        result.AggregateValue = Math.Round(edges.Sum(e => e.VolumeBillionUsd), 2);
        result.Rows = edges.Select(e => new DrilldownRowDto
        {
            Key = $"{e.SourceGeoCode}->{e.TargetGeoCode}:{e.SectorCode}",
            Label = string.IsNullOrWhiteSpace(e.DirectionLabel) ? $"{e.SourceGeoCode} → {e.TargetGeoCode}" : e.DirectionLabel,
            Category = e.SectorCode,
            PrimaryValue = Math.Round(e.VolumeBillionUsd, 2),
            SecondaryValue = Math.Round(e.GrowthRatePct, 2),
            Unit = "% YoY",
            Status = $"Cường độ {e.FlowIntensity:N0}",
            DetailNote = e.Narrative
        }).ToList();
        result.TotalCount = result.Rows.Count;
        result.RelatedDimensions = new List<CrossFilter>
        {
            new() { Dimension = "sector", Value = "SERVICES", Label = "Dịch vụ (SERVICES)", SourceChart = "drilldown" },
            new() { Dimension = "sector", Value = "SCIENCE", Label = "Khoa học & CN (SCIENCE)", SourceChart = "drilldown" },
            new() { Dimension = "geo", Value = "VN", Label = "Hành lang Việt Nam", SourceChart = "drilldown" }
        };
        return result;
    }

    private static IQueryable<SectorFlowEdge> FilterCorridorPair(IQueryable<SectorFlowEdge> query, string pair)
    {
        var parts = pair.Split("->", 2, StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && !string.IsNullOrEmpty(parts[0]) && !string.IsNullOrEmpty(parts[1]))
        {
            var src = parts[0];
            var tgt = parts[1];
            return query.Where(e => e.SourceGeoCode == src && e.TargetGeoCode == tgt);
        }
        return query;
    }

    private async Task<int> ResolveClosestFlowYearAsync(int year, CancellationToken ct)
    {
        var years = await _db.SectorFlowEdges.AsNoTracking().Select(e => e.Year).Distinct().ToListAsync(ct);
        if (years.Count == 0) return year;
        if (years.Contains(year)) return year;
        return years.OrderBy(y => Math.Abs((long)y - year)).First();
    }

    private async Task<int> ResolveClosestMetricYearAsync(int year, CancellationToken ct)
    {
        var years = await _db.SectorAnnualMetrics.AsNoTracking().Select(m => m.Year).Distinct().ToListAsync(ct);
        if (years.Count == 0) return year;
        if (years.Contains(year)) return year;
        return years.OrderBy(y => Math.Abs((long)y - year)).First();
    }

    // ---------------------------------------------------------------------
    // 4. EXPIRING HMAC-SIGNED SNAPSHOTS (POST/GET /api/v1/bi/snapshots)
    // ---------------------------------------------------------------------

    public async Task<SnapshotShareResponseDto> CreateSnapshotAsync(
        CreateSnapshotShareRequest req,
        string createdBy,
        string? originBaseUrl = null,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var ttlHours = Math.Clamp(req.ExpiresInHours, 1, 720);
        var expiresAt = now.AddHours(ttlHours);
        var tokenId = $"snap_{Guid.NewGuid():N}";

        var filtersJson = NormalizeJson(req.FiltersJson, "{}");
        var payloadJson = NormalizeJson(req.PayloadJson, "{}");

        var entity = new SnapshotShare
        {
            TokenId = tokenId,
            Title = req.Title.Trim(),
            ScreenKey = string.IsNullOrWhiteSpace(req.ScreenKey) ? "workspace" : req.ScreenKey.Trim(),
            FiltersJson = filtersJson,
            PayloadJson = payloadJson,
            CreatedBy = string.IsNullOrWhiteSpace(createdBy) ? "operator" : createdBy.Trim(),
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAt,
            AccessCount = 0
        };

        _db.BiSnapshotShares.Add(entity);
        await _db.SaveChangesAsync(ct);

        var signedToken = _tokenSigner.MintToken(tokenId, expiresAt);
        var path = $"/?snapshot={Uri.EscapeDataString(signedToken)}";
        var shareUrl = string.IsNullOrWhiteSpace(originBaseUrl)
            ? path
            : $"{originBaseUrl.TrimEnd('/')}{path}";

        return new SnapshotShareResponseDto
        {
            TokenId = entity.TokenId,
            Token = signedToken,
            ShareUrl = shareUrl,
            Title = entity.Title,
            ScreenKey = entity.ScreenKey,
            FiltersJson = entity.FiltersJson,
            PayloadJson = entity.PayloadJson,
            CreatedBy = entity.CreatedBy,
            CreatedAtUtc = entity.CreatedAtUtc,
            ExpiresAtUtc = entity.ExpiresAtUtc,
            AccessCount = entity.AccessCount
        };
    }

    public async Task<(SnapshotLookupStatus Status, SnapshotShareResponseDto? Data, string? Message)> GetSnapshotByTokenAsync(
        string token,
        CancellationToken ct = default)
    {
        if (!_tokenSigner.TryValidateToken(token, out var tokenId, out _, out var failureReason))
        {
            var isExpired = failureReason?.Contains("hết hạn", StringComparison.OrdinalIgnoreCase) == true;
            return (isExpired ? SnapshotLookupStatus.Expired : SnapshotLookupStatus.InvalidToken, null, failureReason);
        }

        var entity = await _db.BiSnapshotShares
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TokenId == tokenId, ct);

        if (entity == null)
        {
            return (SnapshotLookupStatus.NotFound, null, "Không tìm thấy snapshot được chia sẻ.");
        }

        if (entity.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return (SnapshotLookupStatus.Expired, null, "Liên kết snapshot đã hết hạn hiệu lực.");
        }

        // Cập nhật bộ đếm lượt truy cập an toàn qua EF ExecuteUpdate
        await _db.BiSnapshotShares
            .Where(s => s.Id == entity.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.AccessCount, s => s.AccessCount + 1), ct);

        return (SnapshotLookupStatus.Valid, new SnapshotShareResponseDto
        {
            TokenId = entity.TokenId,
            Token = token,
            ShareUrl = $"/?snapshot={Uri.EscapeDataString(token)}",
            Title = entity.Title,
            ScreenKey = entity.ScreenKey,
            FiltersJson = entity.FiltersJson,
            PayloadJson = entity.PayloadJson,
            CreatedBy = entity.CreatedBy,
            CreatedAtUtc = entity.CreatedAtUtc,
            ExpiresAtUtc = entity.ExpiresAtUtc,
            AccessCount = entity.AccessCount + 1
        }, null);
    }

    private static string NormalizeChannel(string? raw) => (raw ?? "InApp").Trim().ToLowerInvariant() switch
    {
        "email" => "Email",
        "telegram" => "Telegram",
        "webhook" => "Webhook",
        _ => "InApp"
    };

    private static string NormalizeJson(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        try
        {
            using var doc = JsonDocument.Parse(raw.Trim());
            return doc.RootElement.GetRawText();
        }
        catch (JsonException)
        {
            return fallback;
        }
    }
}
