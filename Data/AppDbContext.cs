using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Data;

/// <summary>
/// Ngữ cảnh cơ sở dữ liệu trung tâm của MacroFlow Atlas, hỗ trợ đồng thời Neon PostgreSQL và SQLite.
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>Khởi tạo ngữ cảnh DB với tùy chọn cấu hình EF Core được tiêm qua DI.</summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    /// <summary>Bảng nút địa lý đa cấp (Thế giới -> Quốc gia -> Tỉnh -> Quận -> Xã/Phường).</summary>
    public DbSet<GeoNode> GeoNodes => Set<GeoNode>();

    /// <summary>Bảng danh mục 8 nhóm ngành cấp 1.</summary>
    public DbSet<Sector> Sectors => Set<Sector>();

    /// <summary>Bảng danh mục phân ngành cụ thể cấp 2 (28 ngành chi tiết).</summary>
    public DbSet<SubIndustry> SubIndustries => Set<SubIndustry>();

    /// <summary>Bảng chỉ số đánh giá đầu tư và rủi ro lấn át theo phân ngành cụ thể.</summary>
    public DbSet<SubIndustryMetric> SubIndustryMetrics => Set<SubIndustryMetric>();

    /// <summary>Bảng chỉ số biến động nhóm ngành theo từng năm từ Cổ đại đến Dự báo 2036.</summary>
    public DbSet<SectorAnnualMetric> SectorAnnualMetrics => Set<SectorAnnualMetric>();

    /// <summary>Bảng các cạnh luồng chảy vĩ mô lưu trữ lâu dài để vẽ bản đồ dòng chảy kiểu Windy.com.</summary>
    public DbSet<SectorFlowEdge> SectorFlowEdges => Set<SectorFlowEdge>();

    /// <summary>Bảng chuyển đổi thay thế ngành (quy luật bảo toàn ngành) kèm liên kết bằng chứng thực chứng.</summary>
    public DbSet<IndustryTransition> IndustryTransitions => Set<IndustryTransition>();

    /// <summary>Bảng tài liệu tri thức kinh tế từ World Bank, IMF, IEA, OECD, WEF hoặc người dùng nạp vào.</summary>
    public DbSet<EconomicKnowledgeDoc> EconomicKnowledgeDocs => Set<EconomicKnowledgeDoc>();

    /// <summary>Bảng từ khóa kinh tế được trích xuất và tính động lượng.</summary>
    public DbSet<ExtractedKeyword> ExtractedKeywords => Set<ExtractedKeyword>();

    /// <summary>Bảng tín hiệu các ngành mới nổi được phát hiện từ cụm từ khóa.</summary>
    public DbSet<EmergingIndustrySignal> EmergingIndustrySignals => Set<EmergingIndustrySignal>();

    /// <summary>Bảng các sự kiện lịch sử và cột mốc dự báo tương lai.</summary>
    public DbSet<HistoricalMacroEvent> HistoricalMacroEvents => Set<HistoricalMacroEvent>();

    /// <summary>Bảng nhật ký các phiên quét tri thức.</summary>
    public DbSet<ScanJobLog> ScanJobLogs => Set<ScanJobLog>();

    /// <summary>Bảng danh mục sản phẩm, hàng hóa và dịch vụ kinh tế chiến lược toàn cầu và Việt Nam.</summary>
    public DbSet<EconomicProduct> EconomicProducts => Set<EconomicProduct>();

    /// <summary>Bảng quy tắc cảnh báo Watchlist tỷ giá, hàng hóa, cước vận tải và vĩ mô.</summary>
    public DbSet<MacroWatchAlertRule> MacroWatchAlertRules => Set<MacroWatchAlertRule>();

    /// <summary>Bảng lịch sử kích hoạt cảnh báo Watchlist.</summary>
    public DbSet<MacroTriggeredAlert> MacroTriggeredAlerts => Set<MacroTriggeredAlert>();

    /// <summary>Bảng đăng ký gửi bản tin BI Pulse định kỳ.</summary>
    public DbSet<ReportPulseSubscription> ReportPulseSubscriptions => Set<ReportPulseSubscription>();

    /// <summary>Bảng lưu trữ các bản tin tổng hợp ScheduledDigest đã phát/kiểm thử.</summary>
    public DbSet<ScheduledDigest> ScheduledDigests => Set<ScheduledDigest>();

    /// <summary>Bảng lưu trữ Snapshot BI chia sẻ công khai kèm thời hạn hết hạn.</summary>
    public DbSet<SnapshotShare> BiSnapshotShares => Set<SnapshotShare>();

    /// <summary>Cấu hình khóa và chỉ mục truy vấn nhanh.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<GeoNode>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => new { x.Level, x.ParentCode });
            entity.HasIndex(x => new { x.Lat, x.Lng });
        });

        modelBuilder.Entity<Sector>(entity =>
        {
            entity.HasKey(x => x.Code);
        });

        modelBuilder.Entity<SubIndustry>(entity =>
        {
            entity.HasKey(x => x.Code);
            entity.HasIndex(x => x.SectorCode);
        });

        modelBuilder.Entity<SubIndustryMetric>(entity =>
        {
            entity.HasIndex(x => new { x.GeoCode, x.SubIndustryCode, x.Year }).IsUnique();
        });

        modelBuilder.Entity<SectorAnnualMetric>(entity =>
        {
            entity.HasIndex(x => new { x.GeoCode, x.SectorCode, x.Year }).IsUnique();
            entity.HasIndex(x => new { x.Year, x.SectorCode });
        });

        modelBuilder.Entity<SectorFlowEdge>(entity =>
        {
            entity.HasIndex(x => new { x.Year, x.SectorCode, x.SubIndustryCode });
            entity.HasIndex(x => new { x.SourceGeoCode, x.TargetGeoCode });
        });

        modelBuilder.Entity<IndustryTransition>(entity =>
        {
            entity.HasIndex(x => new { x.GeoCode, x.FromYear, x.ToYear });
        });

        modelBuilder.Entity<EconomicKnowledgeDoc>(entity =>
        {
            entity.HasIndex(x => new { x.GeoCode, x.Year });
        });

        modelBuilder.Entity<ExtractedKeyword>(entity =>
        {
            entity.HasIndex(x => new { x.GeoCode, x.Year, x.Keyword });
        });

        modelBuilder.Entity<EmergingIndustrySignal>(entity =>
        {
            entity.HasIndex(x => new { x.GeoCode, x.DetectedYear });
        });

        modelBuilder.Entity<HistoricalMacroEvent>(entity =>
        {
            entity.HasIndex(x => new { x.Year, x.GeoCode });
            entity.HasIndex(x => x.Era);
        });

        modelBuilder.Entity<ScanJobLog>(entity =>
        {
            entity.HasIndex(x => x.StartedAtUtc);
        });

        modelBuilder.Entity<EconomicProduct>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => new { x.SectorCode, x.SubIndustryCode });
            entity.HasIndex(x => x.InvestmentVerdict);
            entity.HasIndex(x => x.EraTag);
        });

        modelBuilder.Entity<MacroWatchAlertRule>(entity =>
        {
            entity.HasIndex(x => x.RuleCode).IsUnique();
            entity.HasIndex(x => new { x.Category, x.IsEnabled });
        });

        modelBuilder.Entity<MacroTriggeredAlert>(entity =>
        {
            entity.HasIndex(x => x.TriggeredAtUtc);
            entity.HasIndex(x => new { x.RuleId, x.IsAcknowledged });
        });

        modelBuilder.Entity<ReportPulseSubscription>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => new { x.IsEnabled, x.NextRunAtUtc });
        });

        modelBuilder.Entity<ScheduledDigest>(entity =>
        {
            entity.HasIndex(x => new { x.SubscriptionId, x.GeneratedAtUtc });
        });

        modelBuilder.Entity<SnapshotShare>(entity =>
        {
            entity.HasIndex(x => x.TokenId).IsUnique();
            entity.HasIndex(x => x.ExpiresAtUtc);
        });
    }
}
