using MacroFlowAtlas.Data;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Quản lý Quy tắc Watchlist theo dõi Tỷ giá (USD/VND, CNY/VND), Hàng hóa (Dầu, Vàng),
/// Cước container &amp; Chỉ số Vĩ mô kèm đánh giá kích hoạt ngưỡng.
/// </summary>
public sealed class MacroWatchlistService
{
    private readonly AppDbContext _db;
    private readonly RealtimeFeedState? _realtimeState;

    public MacroWatchlistService(AppDbContext db, RealtimeFeedState? realtimeState = null)
    {
        _db = db;
        _realtimeState = realtimeState;
    }

    public async Task<List<WatchTelemetryMetricDto>> BuildLiveTelemetryAsync(CancellationToken ct = default)
    {
        var snap = _realtimeState?.GetSnapshot();
        var usdCny = snap?.FxRates?.FirstOrDefault(x => x.Currency == "CNY")?.RatePerUsd ?? 7.24;
        var usdEur = snap?.FxRates?.FirstOrDefault(x => x.Currency == "EUR")?.RatePerUsd ?? 0.92;
        var btcPrice = snap?.CryptoWatch?.FirstOrDefault(x => x.Symbol == "BTC")?.PriceUsd ?? 91500.0;

        // Tỷ giá USD/VND neo theo biến động rổ USD toàn cầu (EUR & CNY)
        var usdVnd = Math.Round(25450.0 + (usdCny - 7.24) * 380.0 + (usdEur - 0.92) * 1400.0, 0);
        var cnyVnd = usdCny > 0 ? Math.Round(usdVnd / usdCny, 2) : 3515.0;

        var vnServices = await _db.SectorAnnualMetrics.AsNoTracking()
            .Where(m => m.GeoCode == "VN" && m.SectorCode == "SERVICES" && m.Year == 2026)
            .Select(m => m.GrowthRatePct)
            .FirstOrDefaultAsync(ct);
        var vnServiceGrowth = vnServices != 0 ? Math.Round(vnServices, 2) : 6.8;

        // Hàng hóa & vận tải đồng bộ theo nhịp snap toàn cầu
        var brentOil = Math.Round(78.4 + Math.Max(0, usdEur - 0.90) * 45.0, 2);
        var goldXau = Math.Round(2685.0 + (btcPrice > 90000 ? 35.0 : 0.0), 1);
        var freightFeu = Math.Round(3180.0 + (brentOil - 78.0) * 35.0, 0);

        // shortcut: chưa nối nguồn giá dầu, vàng, cước biển; ghi rõ là số mẫu, đổi khi có nguồn thật
        const string sample = "Số mẫu, chưa nối nguồn giá";
        var fxSrc = snap?.FxLive == true ? snap.FxSource : sample;
        var vndSrc = snap?.FxLive == true ? $"Ước tính từ {snap.FxSource}" : sample;

        return new List<WatchTelemetryMetricDto>
        {
            new() { Code = "USD/VND", Label = "Tỷ giá USD/VND", Category = "FX", CurrentValue = usdVnd, Unit = "VND", Source = vndSrc },
            new() { Code = "CNY/VND", Label = "Tỷ giá CNY/VND (1688)", Category = "FX", CurrentValue = cnyVnd, Unit = "VND", Source = vndSrc },
            new() { Code = "USD/CNY", Label = "Tỷ giá USD/CNY", Category = "FX", CurrentValue = Math.Round(usdCny, 4), Unit = "CNY", Source = fxSrc },
            new() { Code = "BRENT_OIL", Label = "Dầu thô Brent", Category = "Commodity", CurrentValue = brentOil, Unit = "USD/thùng", Source = sample },
            new() { Code = "GOLD_XAU", Label = "Vàng Thế giới (XAU)", Category = "Commodity", CurrentValue = goldXau, Unit = "USD/oz", Source = sample },
            new() { Code = "FREIGHT_TEU", Label = "Cước Biển Container FEU", Category = "Freight", CurrentValue = freightFeu, Unit = "USD/FEU", Source = sample },
            new() { Code = "VN_SERVICES_GROWTH", Label = "Tăng trưởng Dịch vụ VN 2026", Category = "Macro", CurrentValue = vnServiceGrowth, Unit = "% YoY", Source = "MacroFlow DB" },
            new() { Code = "BTC", Label = "Bitcoin (Chỉ báo Thanh khoản)", Category = "FX", CurrentValue = Math.Round(btcPrice, 0), Unit = "USD", Source = "Web3 Watch" }
        };
    }

    public async Task<MacroPagedResponseDto<MacroWatchAlertRule>> GetRulesPagedAsync(
        string? q = null,
        string? category = null,
        bool? enabled = null,
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default)
    {
        var query = _db.MacroWatchAlertRules.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var cat = category.Trim();
            query = query.Where(r => r.Category == cat);
        }

        if (enabled.HasValue)
        {
            query = query.Where(r => r.IsEnabled == enabled.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = DbUtil.BuildContainsPattern(q.Trim());
            query = _db.Database.IsNpgsql()
                ? query.Where(r => EF.Functions.ILike(r.RuleName, pattern, "\\") || EF.Functions.ILike(r.RuleCode, pattern, "\\") || EF.Functions.ILike(r.AssetOrMetricCode, pattern, "\\"))
                : query.Where(r => EF.Functions.Like(r.RuleName, pattern, "\\") || EF.Functions.Like(r.RuleCode, pattern, "\\") || EF.Functions.Like(r.AssetOrMetricCode, pattern, "\\"));
        }

        var safeSize = pageSize is 15 or 25 or 50 ? pageSize : 15;
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)safeSize));
        var safePage = Math.Clamp(page, 1, totalPages);

        var items = await query
            .AsNoTracking()
            .OrderByDescending(r => r.IsEnabled)
            .ThenBy(r => r.Id)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .ToListAsync(ct);

        return new MacroPagedResponseDto<MacroWatchAlertRule>
        {
            Items = items,
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize,
            TotalPages = totalPages
        };
    }

    public async Task<MacroWatchAlertRule> CreateRuleAsync(UpsertWatchAlertRuleRequest req, CancellationToken ct = default)
    {
        var code = string.IsNullOrWhiteSpace(req.RuleCode)
            ? $"WATCH-{DateTime.UtcNow:yyyyMMddHHmmss}"
            : req.RuleCode.Trim().ToUpperInvariant();

        if (await _db.MacroWatchAlertRules.AnyAsync(r => r.RuleCode == code, ct))
        {
            throw new InvalidOperationException($"Mã quy tắc Watchlist '{code}' đã tồn tại.");
        }

        var rule = new MacroWatchAlertRule
        {
            RuleCode = code,
            RuleName = req.RuleName.Trim(),
            AssetOrMetricCode = req.AssetOrMetricCode.Trim().ToUpperInvariant(),
            Category = string.IsNullOrWhiteSpace(req.Category) ? "FX" : req.Category.Trim(),
            Comparator = NormalizeComparator(req.Comparator),
            ThresholdValue = req.ThresholdValue,
            Unit = (req.Unit ?? string.Empty).Trim(),
            Severity = string.IsNullOrWhiteSpace(req.Severity) ? "Warning" : req.Severity.Trim(),
            IsEnabled = req.IsEnabled,
            Notes = (req.Notes ?? string.Empty).Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.MacroWatchAlertRules.Add(rule);
        await _db.SaveChangesAsync(ct);
        return rule;
    }

    public async Task<MacroWatchAlertRule?> UpdateRuleAsync(int id, UpsertWatchAlertRuleRequest req, CancellationToken ct = default)
    {
        var rule = await _db.MacroWatchAlertRules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule == null) return null;

        rule.RuleName = req.RuleName.Trim();
        rule.AssetOrMetricCode = req.AssetOrMetricCode.Trim().ToUpperInvariant();
        rule.Category = string.IsNullOrWhiteSpace(req.Category) ? rule.Category : req.Category.Trim();
        rule.Comparator = NormalizeComparator(req.Comparator);
        rule.ThresholdValue = req.ThresholdValue;
        rule.Unit = (req.Unit ?? string.Empty).Trim();
        rule.Severity = string.IsNullOrWhiteSpace(req.Severity) ? rule.Severity : req.Severity.Trim();
        rule.IsEnabled = req.IsEnabled;
        rule.Notes = (req.Notes ?? string.Empty).Trim();

        await _db.SaveChangesAsync(ct);
        return rule;
    }

    public async Task<MacroWatchAlertRule?> ToggleRuleAsync(int id, CancellationToken ct = default)
    {
        var rule = await _db.MacroWatchAlertRules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule == null) return null;

        rule.IsEnabled = !rule.IsEnabled;
        await _db.SaveChangesAsync(ct);
        return rule;
    }

    public async Task<bool> DeleteRuleAsync(int id, CancellationToken ct = default)
    {
        var rule = await _db.MacroWatchAlertRules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule == null) return false;

        _db.MacroWatchAlertRules.Remove(rule);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<WatchlistEvaluateResponseDto> EvaluateAllRulesAsync(CancellationToken ct = default)
    {
        var telemetry = await BuildLiveTelemetryAsync(ct);
        var metricMap = telemetry.ToDictionary(m => m.Code, m => m, StringComparer.OrdinalIgnoreCase);
        var rules = await _db.MacroWatchAlertRules.OrderBy(r => r.Id).ToListAsync(ct);
        var now = DateTime.UtcNow;
        var evaluations = new List<WatchRuleEvalDto>();

        foreach (var rule in rules)
        {
            metricMap.TryGetValue(rule.AssetOrMetricCode, out var metric);
            var measured = metric?.CurrentValue ?? 0;
            var triggered = rule.IsEnabled && Compare(measured, rule.Comparator, rule.ThresholdValue);

            rule.LastEvaluatedValue = measured;
            if (triggered)
            {
                rule.LastTriggeredAtUtc = now;
                var msg = $"[{rule.AssetOrMetricCode}] đạt {measured:N2} {rule.Unit} ({rule.Comparator} ngưỡng {rule.ThresholdValue:N2}) — {rule.RuleName}";
                _db.MacroTriggeredAlerts.Add(new MacroTriggeredAlert
                {
                    RuleId = rule.Id,
                    RuleCode = rule.RuleCode,
                    RuleName = rule.RuleName,
                    AssetOrMetricCode = rule.AssetOrMetricCode,
                    MeasuredValue = measured,
                    ThresholdValue = rule.ThresholdValue,
                    Severity = rule.Severity,
                    Message = msg.Length > 470 ? msg[..470] : msg,
                    TriggeredAtUtc = now,
                    IsAcknowledged = false
                });
            }

            evaluations.Add(new WatchRuleEvalDto
            {
                RuleId = rule.Id,
                RuleCode = rule.RuleCode,
                RuleName = rule.RuleName,
                AssetOrMetricCode = rule.AssetOrMetricCode,
                Comparator = rule.Comparator,
                ThresholdValue = rule.ThresholdValue,
                MeasuredValue = measured,
                Unit = rule.Unit,
                Severity = rule.Severity,
                Triggered = triggered,
                Message = triggered
                    ? $"VƯỢT NGƯỠNG ({measured:N2} {rule.Comparator} {rule.ThresholdValue:N2} {rule.Unit})"
                    : $"Trong ngưỡng an toàn ({measured:N2} vs {rule.ThresholdValue:N2} {rule.Unit})"
            });
        }

        await _db.SaveChangesAsync(ct);

        return new WatchlistEvaluateResponseDto
        {
            EvaluatedAtUtc = now,
            Telemetry = telemetry,
            Evaluations = evaluations,
            TriggeredCount = evaluations.Count(e => e.Triggered)
        };
    }

    public async Task<MacroPagedResponseDto<MacroTriggeredAlert>> GetTriggeredAlertsPagedAsync(
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default)
    {
        var query = _db.MacroTriggeredAlerts.AsNoTracking().OrderByDescending(a => a.TriggeredAtUtc).ThenByDescending(a => a.Id);
        var safeSize = pageSize is 15 or 25 or 50 ? pageSize : 15;
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)safeSize));
        var safePage = Math.Clamp(page, 1, totalPages);

        var items = await query.AsNoTracking().Skip((safePage - 1) * safeSize).Take(safeSize).ToListAsync(ct);
        return new MacroPagedResponseDto<MacroTriggeredAlert>
        {
            Items = items,
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize,
            TotalPages = totalPages
        };
    }

    public async Task<MacroTriggeredAlert?> AcknowledgeAlertAsync(int id, CancellationToken ct = default)
    {
        var alert = await _db.MacroTriggeredAlerts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (alert == null) return null;

        alert.IsAcknowledged = true;
        await _db.SaveChangesAsync(ct);
        return alert;
    }

    public async Task<WatchlistBulkMutationResponse> BulkToggleRulesAsync(IEnumerable<int> ids, bool enabled, CancellationToken ct = default)
    {
        var distinctIds = (ids ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToList();
        if (distinctIds.Count == 0)
            return new WatchlistBulkMutationResponse();

        var found = await _db.MacroWatchAlertRules.Where(r => distinctIds.Contains(r.Id)).ToListAsync(ct);
        var updatedIds = new List<int>(found.Count);
        foreach (var r in found)
        {
            r.IsEnabled = enabled;
            updatedIds.Add(r.Id);
        }
        await _db.SaveChangesAsync(ct);

        var updatedSet = updatedIds.ToHashSet();
        return new WatchlistBulkMutationResponse
        {
            RequestedCount = distinctIds.Count,
            UpdatedCount = updatedIds.Count,
            UpdatedIds = updatedIds,
            SkippedIds = distinctIds.Where(id => !updatedSet.Contains(id)).ToList()
        };
    }

    public async Task<WatchlistBulkMutationResponse> BulkAcknowledgeAlertsAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var distinctIds = (ids ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToList();
        if (distinctIds.Count == 0)
            return new WatchlistBulkMutationResponse();

        var found = await _db.MacroTriggeredAlerts.Where(a => distinctIds.Contains(a.Id)).ToListAsync(ct);
        var updatedIds = new List<int>(found.Count);
        foreach (var a in found)
        {
            if (!a.IsAcknowledged)
            {
                a.IsAcknowledged = true;
                updatedIds.Add(a.Id);
            }
        }
        await _db.SaveChangesAsync(ct);

        var updatedSet = updatedIds.ToHashSet();
        return new WatchlistBulkMutationResponse
        {
            RequestedCount = distinctIds.Count,
            UpdatedCount = updatedIds.Count,
            UpdatedIds = updatedIds,
            SkippedIds = distinctIds.Where(id => !updatedSet.Contains(id)).ToList()
        };
    }

    /// <summary>
    /// Thực thi hành động hàng loạt hợp nhất cho Grid Quy tắc, Cảnh báo và Hành lang (ops-bulk-inline-actions-grid).
    /// </summary>
    public async Task<BatchMutationResult> ExecuteBulkActionAsync(BatchActionRequest request, CancellationToken ct = default)
    {
        var distinctIds = (request?.Ids ?? new List<int>()).Where(id => id > 0).Distinct().ToList();
        var target = (request?.Target ?? "rules").Trim().ToLowerInvariant();
        var action = request?.Action ?? BulkAction.Enable;
        var now = DateTime.UtcNow;

        if (distinctIds.Count == 0)
        {
            return new BatchMutationResult
            {
                Target = target,
                Action = action,
                RequestedCount = 0,
                SucceededCount = 0,
                SkippedCount = 0,
                Message = "Chưa có dòng nào được chọn để thao tác hàng loạt.",
                ExecutedAtUtc = now
            };
        }

        var updatedIds = new List<int>();

        if (target == "alerts")
        {
            var found = await _db.MacroTriggeredAlerts.Where(a => distinctIds.Contains(a.Id)).ToListAsync(ct);
            switch (action)
            {
                case BulkAction.Acknowledge:
                    foreach (var a in found)
                    {
                        if (!a.IsAcknowledged)
                        {
                            a.IsAcknowledged = true;
                            updatedIds.Add(a.Id);
                        }
                    }
                    break;
                case BulkAction.Delete:
                    foreach (var a in found)
                    {
                        updatedIds.Add(a.Id);
                    }
                    _db.MacroTriggeredAlerts.RemoveRange(found);
                    break;
                default:
                    throw new InvalidOperationException($"Hành động '{action}' không áp dụng cho bảng cảnh báo.");
            }
            await _db.SaveChangesAsync(ct);
        }
        else if (target == "corridors")
        {
            var found = await _db.SectorFlowEdges.Where(e => distinctIds.Contains(e.Id)).ToListAsync(ct);
            switch (action)
            {
                case BulkAction.Delete:
                    foreach (var e in found) updatedIds.Add(e.Id);
                    _db.SectorFlowEdges.RemoveRange(found);
                    break;
                case BulkAction.UpdateSector:
                    var sec = string.IsNullOrWhiteSpace(request?.SectorCode) ? "SERVICES" : request!.SectorCode!.Trim().ToUpperInvariant();
                    foreach (var e in found)
                    {
                        e.SectorCode = sec;
                        updatedIds.Add(e.Id);
                    }
                    break;
                default:
                    throw new InvalidOperationException($"Hành động '{action}' không áp dụng cho hành lang dòng vốn.");
            }
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            target = "rules";
            var found = await _db.MacroWatchAlertRules.Where(r => distinctIds.Contains(r.Id)).ToListAsync(ct);
            switch (action)
            {
                case BulkAction.Enable:
                    foreach (var r in found)
                    {
                        r.IsEnabled = true;
                        updatedIds.Add(r.Id);
                    }
                    break;
                case BulkAction.Disable:
                    foreach (var r in found)
                    {
                        r.IsEnabled = false;
                        updatedIds.Add(r.Id);
                    }
                    break;
                case BulkAction.SetSeverity:
                    var sev = NormalizeSeverity(request?.Severity);
                    foreach (var r in found)
                    {
                        r.Severity = sev;
                        updatedIds.Add(r.Id);
                    }
                    break;
                case BulkAction.Delete:
                    foreach (var r in found) updatedIds.Add(r.Id);
                    _db.MacroWatchAlertRules.RemoveRange(found);
                    break;
                default:
                    throw new InvalidOperationException($"Hành động '{action}' không áp dụng cho quy tắc Watchlist.");
            }
            await _db.SaveChangesAsync(ct);
        }

        var updatedSet = updatedIds.ToHashSet();
        var skippedIds = distinctIds.Where(id => !updatedSet.Contains(id)).ToList();

        return new BatchMutationResult
        {
            Target = target,
            Action = action,
            RequestedCount = distinctIds.Count,
            SucceededCount = updatedIds.Count,
            SkippedCount = skippedIds.Count,
            UpdatedIds = updatedIds,
            SkippedIds = skippedIds,
            Message = $"Đã thực thi {action} trên {updatedIds.Count}/{distinctIds.Count} bản ghi ({target}).",
            ExecutedAtUtc = now
        };
    }

    private static string NormalizeSeverity(string? raw) => (raw ?? "Warning").Trim().ToLowerInvariant() switch
    {
        "critical" => "Critical",
        "info" => "Info",
        _ => "Warning"
    };

    public async Task<WatchlistPulseDigestDto> BuildPulseDigestAsync(CancellationToken ct = default)
    {
        var telemetry = await BuildLiveTelemetryAsync(ct);
        var totalRules = await _db.MacroWatchAlertRules.AsNoTracking().CountAsync(ct);
        var enabledRules = await _db.MacroWatchAlertRules.AsNoTracking().CountAsync(r => r.IsEnabled, ct);
        var totalAlerts = await _db.MacroTriggeredAlerts.AsNoTracking().CountAsync(ct);
        var unacked = await _db.MacroTriggeredAlerts.AsNoTracking()
            .Where(a => !a.IsAcknowledged)
            .OrderByDescending(a => a.TriggeredAtUtc)
            .ThenByDescending(a => a.Id)
            .ToListAsync(ct);

        var critUnacked = unacked.Where(a => string.Equals(a.Severity, "Critical", StringComparison.OrdinalIgnoreCase)).ToList();
        return new WatchlistPulseDigestDto
        {
            GeneratedAtUtc = DateTime.UtcNow,
            TotalRules = totalRules,
            EnabledRules = enabledRules,
            TotalAlerts = totalAlerts,
            UnacknowledgedAlerts = unacked.Count,
            CriticalUnacknowledged = critUnacked.Count,
            Telemetry = telemetry,
            RecentCriticalAlerts = critUnacked.Take(5).ToList(),
            DigestHeadline = $"BI Pulse · {enabledRules}/{totalRules} quy tắc đang giám sát · {unacked.Count} cảnh báo mở ({critUnacked.Count} Critical)"
        };
    }

    private static string NormalizeComparator(string? raw) => (raw ?? "GT").Trim().ToUpperInvariant() switch
    {
        "GTE" or ">=" => "GTE",
        "LT" or "<" => "LT",
        "LTE" or "<=" => "LTE",
        _ => "GT"
    };

    private static bool Compare(double val, string comparator, double threshold) => comparator switch
    {
        "GTE" => val >= threshold,
        "LT" => val < threshold,
        "LTE" => val <= threshold,
        _ => val > threshold
    };
}
