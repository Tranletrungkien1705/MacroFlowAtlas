using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MacroFlowAtlas.Models;

// =========================================================================
// 1. SCHEDULED PULSE & THRESHOLD ALERTS (ops-scheduled-pulse-threshold-alerts)
// =========================================================================

/// <summary>
/// Cấu hình lịch trình phát bản tin định kỳ (Pulse Schedule) theo múi giờ Việt Nam (+07:00).
/// </summary>
public sealed record PulseSchedule(
    string Frequency,
    string CronExpression,
    string LabelVi,
    string Timezone,
    DateTime NextRunAtUtc)
{
    public static PulseSchedule Resolve(string? frequency, DateTime? fromUtc = null)
    {
        var anchor = fromUtc ?? DateTime.UtcNow;
        var norm = (frequency ?? "DAILY_0800").Trim().ToUpperInvariant();
        return norm switch
        {
            "HOURLY" => new PulseSchedule(
                "HOURLY",
                "0 * * * *",
                "Mỗi giờ (đầu giờ)",
                "Asia/Ho_Chi_Minh",
                new DateTime(anchor.Year, anchor.Month, anchor.Day, anchor.Hour, 0, 0, DateTimeKind.Utc).AddHours(1)),
            "WEEKLY_MON_0800" => new PulseSchedule(
                "WEEKLY_MON_0800",
                "0 8 * * 1",
                "Hàng tuần · Thứ Hai 08:00 (+07)",
                "Asia/Ho_Chi_Minh",
                ComputeNextWeeklyRunUtc(anchor)),
            "MONTHLY_01" => new PulseSchedule(
                "MONTHLY_01",
                "0 8 1 * *",
                "Hàng tháng · Ngày 01 lúc 08:00 (+07)",
                "Asia/Ho_Chi_Minh",
                ComputeNextMonthlyRunUtc(anchor)),
            _ => new PulseSchedule(
                "DAILY_0800",
                "0 8 * * *",
                "Hàng ngày · 08:00 (+07)",
                "Asia/Ho_Chi_Minh",
                ComputeNextDailyRunUtc(anchor))
        };
    }

    private static DateTime ComputeNextDailyRunUtc(DateTime utcNow)
    {
        // 08:00 Asia/Ho_Chi_Minh = 01:00 UTC
        var candidate = new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, 1, 0, 0, DateTimeKind.Utc);
        return candidate <= utcNow ? candidate.AddDays(1) : candidate;
    }

    private static DateTime ComputeNextWeeklyRunUtc(DateTime utcNow)
    {
        var candidate = ComputeNextDailyRunUtc(utcNow);
        int daysUntilMonday = ((int)DayOfWeek.Monday - (int)candidate.DayOfWeek + 7) % 7;
        return candidate.AddDays(daysUntilMonday == 0 && candidate <= utcNow ? 7 : daysUntilMonday);
    }

    private static DateTime ComputeNextMonthlyRunUtc(DateTime utcNow)
    {
        var candidate = new DateTime(utcNow.Year, utcNow.Month, 1, 1, 0, 0, DateTimeKind.Utc);
        return candidate <= utcNow ? candidate.AddMonths(1) : candidate;
    }
}

/// <summary>
/// Đăng ký nhận bản tin BI &amp; Cảnh báo Vĩ mô định kỳ qua Email / Telegram / Webhook / InApp.
/// </summary>
public class ReportPulseSubscription
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(48)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string Name { get; set; } = string.Empty;

    /// <summary>InApp | Email | Telegram | Webhook</summary>
    [Required, MaxLength(32)]
    public string Channel { get; set; } = "InApp";

    [Required, MaxLength(200)]
    public string Recipient { get; set; } = string.Empty;

    /// <summary>HOURLY | DAILY_0800 | WEEKLY_MON_0800 | MONTHLY_01</summary>
    [Required, MaxLength(32)]
    public string Frequency { get; set; } = "DAILY_0800";

    [Required, MaxLength(48)]
    public string CronExpression { get; set; } = "0 8 * * *";

    [Required, MaxLength(48)]
    public string Timezone { get; set; } = "Asia/Ho_Chi_Minh";

    [Required, MaxLength(32)]
    public string GeoScope { get; set; } = "VN";

    [MaxLength(400)]
    public string IncludedMetricsCsv { get; set; } = "USD/VND,CNY/VND,BRENT_OIL,FREIGHT_TEU";

    public bool IsEnabled { get; set; } = true;

    public DateTime? LastSentAtUtc { get; set; }

    public DateTime NextRunAtUtc { get; set; } = DateTime.UtcNow.AddHours(1);

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Bản tin tổng hợp đã lập lịch hoặc gửi kiểm thử từ hệ thống BI Pulse.
/// </summary>
public class ScheduledDigest
{
    [Key]
    public int Id { get; set; }

    public int SubscriptionId { get; set; }

    [Required, MaxLength(48)]
    public string SubscriptionCode { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string SubscriptionName { get; set; } = string.Empty;

    [Required, MaxLength(32)]
    public string Channel { get; set; } = "InApp";

    [MaxLength(200)]
    public string Recipient { get; set; } = string.Empty;

    [MaxLength(32)]
    public string GeoScope { get; set; } = "VN";

    [Required, MaxLength(320)]
    public string DigestHeadline { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string SummaryText { get; set; } = string.Empty;

    public int TriggeredAlertsCount { get; set; }

    public string SnapshotJson { get; set; } = "{}";

    /// <summary>Sent | TestSent | Queued</summary>
    [Required, MaxLength(32)]
    public string DeliveryStatus { get; set; } = "Sent";

    public bool IsTest { get; set; }

    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Hợp đồng Quy tắc Cảnh báo Ngưỡng BI thống nhất với Watchlist.
/// </summary>
public class ThresholdAlertRule
{
    public int Id { get; set; }
    public string RuleCode { get; set; } = string.Empty;
    public string RuleName { get; set; } = string.Empty;
    public string AssetOrMetricCode { get; set; } = "CNY/VND";
    public string Category { get; set; } = "FX";
    public string Comparator { get; set; } = "GT";
    public double ThresholdValue { get; set; }
    public string Unit { get; set; } = "VND";
    public string Severity { get; set; } = "Warning";
    public bool IsEnabled { get; set; } = true;
    public double? LastEvaluatedValue { get; set; }
    public DateTime? LastTriggeredAtUtc { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public class UpsertPulseSubscriptionRequest
{
    [MaxLength(48)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(32)]
    public string Channel { get; set; } = "InApp";

    [Required, MaxLength(200)]
    public string Recipient { get; set; } = string.Empty;

    [Required, MaxLength(32)]
    public string Frequency { get; set; } = "DAILY_0800";

    [MaxLength(32)]
    public string GeoScope { get; set; } = "VN";

    [MaxLength(400)]
    public string IncludedMetricsCsv { get; set; } = "USD/VND,CNY/VND,BRENT_OIL,FREIGHT_TEU";

    public bool IsEnabled { get; set; } = true;
}

public class UpsertThresholdAlertRuleRequest : UpsertWatchAlertRuleRequest
{
}

public class PulseSendTestResponse
{
    public ReportPulseSubscription Subscription { get; set; } = new();
    public ScheduledDigest Digest { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}

public class BiPulsesOverviewDto
{
    public List<ReportPulseSubscription> Subscriptions { get; set; } = new();
    public List<ScheduledDigest> RecentDigests { get; set; } = new();
    public WatchlistPulseDigestDto LiveDigest { get; set; } = new();
}

// =========================================================================
// 2. BULK & INLINE GRID ACTIONS (ops-bulk-inline-actions-grid)
// =========================================================================

[JsonConverter(typeof(FlexibleBulkActionConverter))]
public enum BulkAction
{
    Enable = 1,
    Disable = 2,
    Delete = 3,
    Acknowledge = 4,
    SetSeverity = 5,
    UpdateSector = 6
}

public sealed class FlexibleBulkActionConverter : JsonConverter<BulkAction>
{
    public override BulkAction Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var num) && Enum.IsDefined(typeof(BulkAction), num))
        {
            return (BulkAction)num;
        }

        var raw = reader.GetString()?.Trim();
        if (Enum.TryParse<BulkAction>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        return (raw ?? string.Empty).ToLowerInvariant() switch
        {
            "enable" or "activate" or "on" => BulkAction.Enable,
            "disable" or "deactivate" or "off" => BulkAction.Disable,
            "delete" or "remove" => BulkAction.Delete,
            "ack" or "acknowledge" => BulkAction.Acknowledge,
            "severity" or "set-severity" or "set_severity" => BulkAction.SetSeverity,
            "sector" or "update-sector" or "update_sector" => BulkAction.UpdateSector,
            _ => throw new JsonException($"Hành động hàng loạt '{raw}' không hợp lệ.")
        };
    }

    public override void Write(Utf8JsonWriter writer, BulkAction value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}

public class BatchActionRequest
{
    /// <summary>rules | alerts | corridors</summary>
    [Required, MaxLength(32)]
    public string Target { get; set; } = "rules";

    public BulkAction Action { get; set; } = BulkAction.Enable;

    public List<int> Ids { get; set; } = new();

    [MaxLength(24)]
    public string? Severity { get; set; }

    [MaxLength(32)]
    public string? SectorCode { get; set; }
}

public class BatchMutationResult
{
    public string Target { get; set; } = "rules";
    public BulkAction Action { get; set; }
    public int RequestedCount { get; set; }
    public int SucceededCount { get; set; }
    public int SkippedCount { get; set; }
    public List<int> UpdatedIds { get; set; } = new();
    public List<int> SkippedIds { get; set; } = new();
    public string Message { get; set; } = string.Empty;
    public DateTime ExecutedAtUtc { get; set; } = DateTime.UtcNow;
}

// =========================================================================
// 3. SAVED VIEWS, CROSS-FILTER DRILLDOWN & HMAC SNAPSHOTS
// =========================================================================

public class CrossFilter
{
    public string Dimension { get; set; } = "sector";
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string SourceChart { get; set; } = string.Empty;
}

public class DrilldownQuery
{
    public string Metric { get; set; } = "flow_volume";
    public string Dimension { get; set; } = "sector";
    public string Value { get; set; } = string.Empty;
    public int Year { get; set; } = 2026;
    public string? GeoCode { get; set; }
    public string? Scenario { get; set; } = "baseline";
}

public class DrilldownRowDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double PrimaryValue { get; set; }
    public double SecondaryValue { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DetailNote { get; set; } = string.Empty;
}

public class DrilldownResultDto
{
    public DrilldownQuery Query { get; set; } = new();
    public string TitleVi { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public double AggregateValue { get; set; }
    public string AggregateUnit { get; set; } = string.Empty;
    public List<CrossFilter> Breadcrumb { get; set; } = new();
    public List<string> Columns { get; set; } = new();
    public List<DrilldownRowDto> Rows { get; set; } = new();
    public List<CrossFilter> RelatedDimensions { get; set; } = new();
}

/// <summary>
/// Bản ghi chia sẻ Snapshot BI có thời hạn và chữ ký HMAC chống giả mạo.
/// </summary>
public class SnapshotShare
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(64)]
    public string TokenId { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string ScreenKey { get; set; } = "workspace";

    public string FiltersJson { get; set; } = "{}";

    public string PayloadJson { get; set; } = "{}";

    [MaxLength(128)]
    public string CreatedBy { get; set; } = "operator";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddHours(24);

    public int AccessCount { get; set; }
}

public class CreateSnapshotShareRequest
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = "Báo cáo Vĩ mô MacroFlow";

    [MaxLength(80)]
    public string ScreenKey { get; set; } = "workspace";

    public string? FiltersJson { get; set; }

    public string? PayloadJson { get; set; }

    /// <summary>Thời hạn hiệu lực (giờ), tối đa 720 giờ (30 ngày).</summary>
    [Range(1, 720)]
    public int ExpiresInHours { get; set; } = 48;
}

public class SnapshotShareResponseDto
{
    public string TokenId { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string ShareUrl { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ScreenKey { get; set; } = string.Empty;
    public string FiltersJson { get; set; } = "{}";
    public string PayloadJson { get; set; } = "{}";
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public int AccessCount { get; set; }
}

/// <summary>
/// Trình tạo và xác thực mã token Snapshot công khai ký bằng HMAC-SHA256 + so sánh constant-time.
/// </summary>
public sealed class PublicSnapshotToken
{
    private readonly byte[] _hmacKey;

    public PublicSnapshotToken(string? explicitSecret = null)
    {
        var raw = !string.IsNullOrWhiteSpace(explicitSecret)
            ? explicitSecret
            : Environment.GetEnvironmentVariable("BI_SNAPSHOT_HMAC_KEY")
              ?? Environment.GetEnvironmentVariable("EDGE_PAYLOAD_KEY_K")
              ?? Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET")
              ?? $"{AppContext.BaseDirectory}|MacroFlowAtlas-BI-Snapshot-HMAC-v1";
        _hmacKey = SHA256.HashData(Encoding.UTF8.GetBytes(raw.Trim()));
    }

    public string MintToken(string tokenId, DateTime expiresAtUtc)
    {
        var cleanId = tokenId.Trim();
        var expUnix = new DateTimeOffset(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
        var sig = ComputeSignature(cleanId, expUnix);
        return $"{cleanId}.{expUnix}.{sig}";
    }

    public bool TryValidateToken(
        string? token,
        out string tokenId,
        out DateTime expiresAtUtc,
        out string? failureReason,
        DateTime? nowUtc = null)
    {
        tokenId = string.Empty;
        expiresAtUtc = DateTime.MinValue;
        failureReason = null;

        if (string.IsNullOrWhiteSpace(token))
        {
            failureReason = "Thiếu token snapshot.";
            return false;
        }

        var parts = token.Trim().Split('.', 3);
        if (parts.Length != 3 || string.IsNullOrWhiteSpace(parts[0]) || !long.TryParse(parts[1], out var expUnix))
        {
            failureReason = "Định dạng token snapshot không hợp lệ.";
            return false;
        }

        var candidateId = parts[0].Trim();
        var providedSig = parts[2].Trim();
        if (!TryFromBase64Url(providedSig, out var actualMac) || actualMac.Length != 32)
        {
            failureReason = "Chữ ký token snapshot không hợp lệ.";
            return false;
        }

        var data = Encoding.UTF8.GetBytes($"{candidateId}|{expUnix}");
        Span<byte> expectedMac = stackalloc byte[32];
        HMACSHA256.HashData(_hmacKey, data, expectedMac);

        if (!CryptographicOperations.FixedTimeEquals(actualMac, expectedMac))
        {
            failureReason = "Chữ ký HMAC token snapshot không khớp.";
            return false;
        }

        expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;
        var current = nowUtc ?? DateTime.UtcNow;
        if (expiresAtUtc <= current)
        {
            failureReason = "Liên kết snapshot đã hết hạn.";
            return false;
        }

        tokenId = candidateId;
        return true;
    }

    private string ComputeSignature(string tokenId, long expUnix)
    {
        var data = Encoding.UTF8.GetBytes($"{tokenId}|{expUnix}");
        var mac = HMACSHA256.HashData(_hmacKey, data);
        return ToBase64Url(mac);
    }

    private static string ToBase64Url(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryFromBase64Url(string input, out byte[] bytes)
    {
        bytes = Array.Empty<byte>();
        try
        {
            var s = input.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
                case 0: break;
                default: return false;
            }
            bytes = Convert.FromBase64String(s);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
