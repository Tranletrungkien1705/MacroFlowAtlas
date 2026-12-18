using System.ComponentModel.DataAnnotations;

namespace MacroFlowAtlas.Models;

/// <summary>
/// Quy tắc cảnh báo ngưỡng vĩ mô, tỷ giá (CNY/VND, USD/VND), hàng hóa (Dầu, Vàng) và cước vận tải.
/// </summary>
public class MacroWatchAlertRule
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(48)]
    public string RuleCode { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string RuleName { get; set; } = string.Empty;

    /// <summary>USD/VND | CNY/VND | USD/CNY | BRENT_OIL | GOLD_XAU | FREIGHT_TEU | BTC | VN_SERVICES_GROWTH</summary>
    [Required, MaxLength(48)]
    public string AssetOrMetricCode { get; set; } = "CNY/VND";

    /// <summary>FX | Commodity | Freight | Macro</summary>
    [Required, MaxLength(32)]
    public string Category { get; set; } = "FX";

    /// <summary>GT | GTE | LT | LTE</summary>
    [Required, MaxLength(12)]
    public string Comparator { get; set; } = "GT";

    public double ThresholdValue { get; set; }

    [MaxLength(24)]
    public string Unit { get; set; } = "VND";

    /// <summary>Info | Warning | Critical</summary>
    [Required, MaxLength(24)]
    public string Severity { get; set; } = "Warning";

    public bool IsEnabled { get; set; } = true;

    public double? LastEvaluatedValue { get; set; }

    public DateTime? LastTriggeredAtUtc { get; set; }

    [MaxLength(400)]
    public string Notes { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Nhật ký cảnh báo Watchlist đã kích hoạt khi chỉ số vượt ngưỡng.
/// </summary>
public class MacroTriggeredAlert
{
    [Key]
    public int Id { get; set; }

    public int RuleId { get; set; }

    [Required, MaxLength(48)]
    public string RuleCode { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string RuleName { get; set; } = string.Empty;

    [Required, MaxLength(48)]
    public string AssetOrMetricCode { get; set; } = string.Empty;

    public double MeasuredValue { get; set; }

    public double ThresholdValue { get; set; }

    [Required, MaxLength(24)]
    public string Severity { get; set; } = "Warning";

    [Required, MaxLength(480)]
    public string Message { get; set; } = string.Empty;

    public DateTime TriggeredAtUtc { get; set; } = DateTime.UtcNow;

    public bool IsAcknowledged { get; set; }
}

/// <summary>Yêu cầu Thêm/Sửa Sản phẩm &amp; Hàng hóa kinh tế (Master CRUD).</summary>
public class UpsertEconomicProductRequest
{
    [Required, MaxLength(48)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string NameVi { get; set; } = string.Empty;

    [MaxLength(180)]
    public string NameEn { get; set; } = string.Empty;

    [MaxLength(32)]
    public string HsCode { get; set; } = string.Empty;

    [Required, MaxLength(32)]
    public string SectorCode { get; set; } = "SCIENCE";

    [Required, MaxLength(48)]
    public string SubIndustryCode { get; set; } = "SEMICONDUCTOR";

    [MaxLength(64)]
    public string EraTag { get; set; } = "Hiện đại 2026";

    [MaxLength(240)]
    public string PrimaryRegions { get; set; } = "VN,WORLD";

    [MaxLength(140)]
    public string ExportHub { get; set; } = "Việt Nam / Đông Á";

    [MaxLength(140)]
    public string ImportHub { get; set; } = "Hoa Kỳ / EU";

    [Range(0, 100000)]
    public double MarketSizeUsdBn { get; set; } = 25;

    [Range(-100, 100)]
    public double GrossMarginPct { get; set; } = 28;

    [Range(-50, 200)]
    public double Cagr2026To2036Pct { get; set; } = 14.5;

    [MaxLength(240)]
    public string ReplacesProduct { get; set; } = string.Empty;

    [MaxLength(240)]
    public string NextGenReplacement { get; set; } = string.Empty;

    [MaxLength(600)]
    public string ValueChainSummary { get; set; } = string.Empty;

    [Required, MaxLength(800)]
    public string ActionableOpportunityVi { get; set; } = string.Empty;

    [MaxLength(48)]
    public string InvestmentVerdict { get; set; } = "TÍCH LŨY";

    [MaxLength(500)]
    public string EvidenceUrl { get; set; } = "https://www.worldbank.org/en/country/vietnam";

    [Required, MaxLength(800)]
    public string SummaryVi { get; set; } = string.Empty;

    public string ImageUrls { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string VideoUrl { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string PdfSpecUrl { get; set; } = string.Empty;
}

/// <summary>Phản hồi phân trang chuẩn 15 / 25 / 50 cho danh mục hành lang &amp; Watchlist.</summary>
public class MacroPagedResponseDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

/// <summary>Yêu cầu Thêm/Sửa quy tắc Watchlist.</summary>
public class UpsertWatchAlertRuleRequest
{
    [MaxLength(48)]
    public string RuleCode { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string RuleName { get; set; } = string.Empty;

    [Required, MaxLength(48)]
    public string AssetOrMetricCode { get; set; } = "CNY/VND";

    [Required, MaxLength(32)]
    public string Category { get; set; } = "FX";

    [Required, MaxLength(12)]
    public string Comparator { get; set; } = "GT";

    public double ThresholdValue { get; set; }

    [MaxLength(24)]
    public string Unit { get; set; } = "VND";

    [MaxLength(24)]
    public string Severity { get; set; } = "Warning";

    public bool IsEnabled { get; set; } = true;

    [MaxLength(400)]
    public string Notes { get; set; } = string.Empty;
}

/// <summary>Chỉ số đo lường trực tiếp dùng cho Watchlist.</summary>
public class WatchTelemetryMetricDto
{
    public string Code { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double CurrentValue { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
}

public class WatchRuleEvalDto
{
    public int RuleId { get; set; }
    public string RuleCode { get; set; } = string.Empty;
    public string RuleName { get; set; } = string.Empty;
    public string AssetOrMetricCode { get; set; } = string.Empty;
    public string Comparator { get; set; } = string.Empty;
    public double ThresholdValue { get; set; }
    public double MeasuredValue { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public bool Triggered { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class WatchlistEvaluateResponseDto
{
    public DateTime EvaluatedAtUtc { get; set; }
    public List<WatchTelemetryMetricDto> Telemetry { get; set; } = new();
    public List<WatchRuleEvalDto> Evaluations { get; set; } = new();
    public int TriggeredCount { get; set; }
}

public class BulkWatchIdsRequest
{
    public List<int> Ids { get; set; } = new();
}

public class BulkWatchToggleRequest
{
    public List<int> Ids { get; set; } = new();
    public bool Enabled { get; set; }
}

public class WatchlistBulkMutationResponse
{
    public int RequestedCount { get; set; }
    public int UpdatedCount { get; set; }
    public List<int> UpdatedIds { get; set; } = new();
    public List<int> SkippedIds { get; set; } = new();
}

public class WatchlistPulseDigestDto
{
    public DateTime GeneratedAtUtc { get; set; }
    public int TotalRules { get; set; }
    public int EnabledRules { get; set; }
    public int TotalAlerts { get; set; }
    public int UnacknowledgedAlerts { get; set; }
    public int CriticalUnacknowledged { get; set; }
    public List<WatchTelemetryMetricDto> Telemetry { get; set; } = new();
    public List<MacroTriggeredAlert> RecentCriticalAlerts { get; set; } = new();
    public string DigestHeadline { get; set; } = string.Empty;
}

/// <summary>Kịch bản giả định mô phỏng cú sốc vĩ mô tương tác (không ghi đè DB gốc).</summary>
public class MacroShockRequest
{
    public string GeoCode { get; set; } = "VN";
    public int Year { get; set; } = 2026;

    /// <summary>Biến động tỷ giá USD/VND (%, ví dụ +5 nghĩa là VND mất giá 5% so với USD).</summary>
    [Range(-30, 50)]
    public double UsdVndChangePct { get; set; } = 5.0;

    /// <summary>Biến động tỷ giá CNY/VND (%, ví dụ +3).</summary>
    [Range(-30, 50)]
    public double CnyVndChangePct { get; set; } = 0.0;

    /// <summary>Biến động giá cước vận tải biển &amp; air cargo (%, ví dụ +30).</summary>
    [Range(-50, 200)]
    public double FreightSpikePct { get; set; } = 30.0;

    /// <summary>Sốc thuế quan nhập khẩu/đối ứng tại Mỹ &amp; EU (điểm %, ví dụ +15).</summary>
    [Range(-25, 60)]
    public double TariffShockPct { get; set; } = 15.0;

    /// <summary>Biến động giá dầu Brent (%, ví dụ +15).</summary>
    [Range(-60, 150)]
    public double OilPriceChangePct { get; set; } = 0.0;

    /// <summary>Điều chỉnh lãi suất chính sách (điểm cơ bản bps, ví dụ +50).</summary>
    [Range(-400, 600)]
    public double InterestRateBps { get; set; } = 0.0;
}

public class MacroShockPresetDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public MacroShockRequest Parameters { get; set; } = new();
}

public class ShockSectorImpactDto
{
    public string SectorCode { get; set; } = string.Empty;
    public string SectorName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#38bdf8";
    public double BaselineGrowthPct { get; set; }
    public double SimulatedGrowthPct { get; set; }
    public double GrowthDeltaPct { get; set; }
    public double BaselineGdpUsdBn { get; set; }
    public double SimulatedGdpUsdBn { get; set; }
    public double GdpDeltaUsdBn { get; set; }
    public string ImpactVerdict { get; set; } = string.Empty;
    public string TransmissionChannel { get; set; } = string.Empty;
}

public class ShockProductImpactDto
{
    public string ProductCode { get; set; } = string.Empty;
    public string NameVi { get; set; } = string.Empty;
    public string HsCode { get; set; } = string.Empty;
    public string SectorCode { get; set; } = string.Empty;
    public double BaselineGrossMarginPct { get; set; }
    public double CostPressurePct { get; set; }
    public double FxNetEffectPct { get; set; }
    public double TariffHitPct { get; set; }
    public double SimulatedGrossMarginPct { get; set; }
    public double MarginDeltaPct { get; set; }
    public double SimulatedCagrPct { get; set; }
    public string StressVerdict { get; set; } = string.Empty;
}

public class MacroShockSimulationResultDto
{
    public string GeoCode { get; set; } = string.Empty;
    public string GeoName { get; set; } = string.Empty;
    public int Year { get; set; }
    public MacroShockRequest AppliedShock { get; set; } = new();
    public double ShockSeverityScore { get; set; }
    public string RiskTier { get; set; } = string.Empty;
    public double BaselineTotalGdpUsdBn { get; set; }
    public double SimulatedTotalGdpUsdBn { get; set; }
    public double TotalGdpDeltaUsdBn { get; set; }
    public double AvgBaselineMarginPct { get; set; }
    public double AvgSimulatedMarginPct { get; set; }
    public string SummaryNarrativeVi { get; set; } = string.Empty;
    public List<ShockSectorImpactDto> ImpactedSectors { get; set; } = new();
    public List<ShockProductImpactDto> ImpactedProducts { get; set; } = new();
    public List<string> MitigationActions { get; set; } = new();
}
