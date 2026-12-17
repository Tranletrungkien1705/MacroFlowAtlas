using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MacroFlowAtlas.Models;

/// <summary>
/// Thực thể nút địa lý đa cấp từ Vùng Thế giới -> Quốc gia -> Tỉnh/Thành phố -> Quận/Huyện -> Xã/Phường.
/// </summary>
public class GeoNode
{
    /// <summary>Khóa chính tự tăng trong cơ sở dữ liệu.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Mã định danh duy nhất của thực thể địa lý (ví dụ: VN, VN-HN, VN-HN-CG, VN-HN-CG-DV).</summary>
    [Required, MaxLength(64)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên hiển thị tiếng Việt của địa bàn.</summary>
    [Required, MaxLength(180)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Tên tiếng Anh chuẩn quốc tế dùng cho đối chiếu World Bank / dữ liệu mở.</summary>
    [MaxLength(180)]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Cấp độ hành chính: 0=GlobalRegion, 1=Country, 2=Province, 3=District, 4=Ward.</summary>
    public int Level { get; set; }

    /// <summary>Mã địa bàn cha trực tiếp (null nếu là cấp cao nhất).</summary>
    [MaxLength(64)]
    public string? ParentCode { get; set; }

    /// <summary>Vĩ độ tâm địa bàn (hệ tọa độ WGS84).</summary>
    public double Lat { get; set; }

    /// <summary>Kinh độ tâm địa bàn (hệ tọa độ WGS84).</summary>
    public double Lng { get; set; }

    /// <summary>Mức thu phóng bản đồ tối thiểu để hiển thị nút địa lý này.</summary>
    public int ZoomMin { get; set; }

    /// <summary>Mức thu phóng bản đồ tối đa phù hợp với cấp độ địa lý.</summary>
    public int ZoomMax { get; set; }

    /// <summary>Quy mô dân số ước tính (đơn vị: người).</summary>
    public long Population { get; set; }

    /// <summary>Diện tích tự nhiên (đơn vị: km2).</summary>
    public double AreaKm2 { get; set; }

    /// <summary>Mã tiền tệ chính thức tại địa bàn (VND, USD, EUR...).</summary>
    [MaxLength(16)]
    public string CurrencyCode { get; set; } = "USD";

    /// <summary>Tóm tắt đặc trưng kinh tế - xã hội của địa bàn.</summary>
    [MaxLength(1000)]
    public string Summary { get; set; } = string.Empty;
}

/// <summary>
/// Danh mục nhóm ngành kinh tế - xã hội cấp 1 được theo dõi trên bản đồ luồng biến động.
/// </summary>
public class Sector
{
    /// <summary>Mã nhóm ngành duy nhất: ECONOMY, HEALTHCARE, SCIENCE, CONSTRUCTION, SERVICES, INDUSTRY, AGRICULTURE, ENERGY.</summary>
    [Key, MaxLength(32)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nhóm ngành bằng tiếng Việt.</summary>
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã màu HEX dùng để vẽ các đường dòng chảy Windy-style trên bản đồ.</summary>
    [Required, MaxLength(16)]
    public string ColorHex { get; set; } = "#38bdf8";

    /// <summary>Khóa biểu tượng giao diện đại diện cho ngành.</summary>
    [MaxLength(64)]
    public string IconKey { get; set; } = "activity";

    /// <summary>Mô tả phạm vi và vai trò của ngành trong nền kinh tế.</summary>
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Cờ xác định ngành này có phải động lực tác động trực tiếp lên Ngành Dịch vụ hay không.</summary>
    public bool IsServiceDriver { get; set; }
}

/// <summary>
/// Phân ngành cụ thể cấp 2 trực thuộc một Nhóm ngành (ví dụ: FINTECH, CRYPTO_WEB3, SEMICONDUCTOR, INFRASTRUCTURE_HIGHWAY...).
/// </summary>
public class SubIndustry
{
    /// <summary>Mã phân ngành duy nhất (ví dụ: FINTECH, CRYPTO_WEB3, SEMICONDUCTOR).</summary>
    [Key, MaxLength(48)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Mã nhóm ngành cha (tham chiếu Sector.Code).</summary>
    [Required, MaxLength(32)]
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Tên phân ngành bằng tiếng Việt.</summary>
    [Required, MaxLength(160)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Mô tả chi tiết mô hình hoạt động và vị thế chuỗi giá trị của phân ngành.</summary>
    [MaxLength(600)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Mức độ thâm dụng vốn (Thấp | Trung bình | Cao | Rất cao).</summary>
    [MaxLength(32)]
    public string CapitalIntensity { get; set; } = "Trung bình";

    /// <summary>Độ nhạy cảm chính sách vĩ mô và điều tiết nhà nước (0 - 100).</summary>
    public double PolicySensitivity { get; set; }

    /// <summary>Rủi ro bị tự động hóa/AI thay thế (%).</summary>
    public double AutomationRiskPct { get; set; }

    /// <summary>Giai đoạn trưởng thành: Declining | Mature | Growing | Emerging.</summary>
    [MaxLength(32)]
    public string MaturityStage { get; set; } = "Growing";

    /// <summary>Biên lợi nhuận gộp bình quân ước tính (%).</summary>
    public double AvgMarginPct { get; set; }

    /// <summary>Rào cản gia nhập ngành (Thấp | Trung bình | Cao).</summary>
    [MaxLength(32)]
    public string EntryBarrier { get; set; } = "Trung bình";
}

/// <summary>
/// Chỉ số đánh giá đầu tư và tác động chính sách của từng phân ngành cụ thể tại địa bàn và năm xác định.
/// </summary>
public class SubIndustryMetric
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Mã địa bàn.</summary>
    [Required, MaxLength(64)]
    public string GeoCode { get; set; } = string.Empty;

    /// <summary>Mã phân ngành (tham chiếu SubIndustry.Code).</summary>
    [Required, MaxLength(48)]
    public string SubIndustryCode { get; set; } = string.Empty;

    /// <summary>Năm đánh giá hoặc dự báo.</summary>
    public int Year { get; set; }

    /// <summary>Tốc độ tăng trưởng của phân ngành (%).</summary>
    public double GrowthRatePct { get; set; }

    /// <summary>Tỷ trọng đóng góp của phân ngành trong cơ cấu GDP địa bàn (%).</summary>
    public double SharePct { get; set; }

    /// <summary>Điểm hấp dẫn đầu tư tổng hợp (0 - 100).</summary>
    public double InvestmentScore { get; set; }

    /// <summary>Điểm quỹ đạo kinh tế - công nghệ toàn cầu (0 - 100), độc lập với độ trễ pháp lý nội địa.</summary>
    public double GlobalTrajectoryScore { get; set; }

    /// <summary>Điểm hỗ trợ hoặc điều tiết từ chính sách/tín dụng (-100 đến +100).</summary>
    public double PolicySupportScore { get; set; }

    /// <summary>Ghi chú trung lập về giai đoạn thị trường nội địa (Sandbox / Theo dõi toàn cầu / Mở rộng).</summary>
    [MaxLength(320)]
    public string LocalMaturityNote { get; set; } = string.Empty;

    /// <summary>Mức độ rủi ro bị lấn át nguồn lực (Thấp | Trung bình | Cao).</summary>
    [MaxLength(32)]
    public string CrowdingOutRisk { get; set; } = "Thấp";

    /// <summary>Khuyến nghị đầu tư: NÊN ĐẦU TƯ | THEO DÕI TOÀN CẦU | THEO DÕI | TRÁNH / CHUYỂN ĐỔI.</summary>
    [MaxLength(48)]
    public string Recommendation { get; set; } = "THEO DÕI";

    /// <summary>Luận giải chi tiết cơ sở khuyến nghị đầu tư.</summary>
    [MaxLength(800)]
    public string Rationale { get; set; } = string.Empty;
}

/// <summary>
/// Chỉ số biến động nhóm ngành theo năm cho từng địa bàn (hỗ trợ từ năm âm TCN đến dự báo 2027-2036).
/// </summary>
public class SectorAnnualMetric
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Mã địa bàn (tham chiếu GeoNode.Code).</summary>
    [Required, MaxLength(64)]
    public string GeoCode { get; set; } = string.Empty;

    /// <summary>Mã ngành (tham chiếu Sector.Code).</summary>
    [Required, MaxLength(32)]
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Năm quan sát hoặc năm dự báo (số âm biểu diễn năm TCN).</summary>
    public int Year { get; set; }

    /// <summary>Chỉ số sức mạnh/hoạt động chuẩn hóa theo thang 0 - 1000.</summary>
    public double IndexValue { get; set; }

    /// <summary>Giá trị đóng góp ước tính (tỷ USD).</summary>
    public double GdpBillionUsd { get; set; }

    /// <summary>Tốc độ tăng trưởng hàng năm (%).</summary>
    public double GrowthRatePct { get; set; }

    /// <summary>Tỷ trọng lao động của ngành trong địa bàn (%).</summary>
    public double EmploymentSharePct { get; set; }

    /// <summary>Điểm tác động lan tỏa tới Ngành Dịch vụ (0 - 100).</summary>
    public double ServiceImpactScore { get; set; }

    /// <summary>Đánh dấu bản ghi là dữ liệu dự báo tương lai (true cho 2027-2036).</summary>
    public bool IsForecast { get; set; }

    /// <summary>Biên độ tin cậy dưới (P10) của chỉ số IndexValue.</summary>
    public double ConfidenceLow { get; set; }

    /// <summary>Biên độ tin cậy trên (P90) của chỉ số IndexValue.</summary>
    public double ConfidenceHigh { get; set; }

    /// <summary>Ghi chú nguồn gốc số liệu hoặc phương pháp mô hình hóa.</summary>
    [MaxLength(400)]
    public string SourceNote { get; set; } = string.Empty;
}

/// <summary>
/// Cạnh dòng chảy vĩ mô được lưu trữ vĩnh viễn trong DB server để vẽ luồng chuyển động kiểu Windy.com.
/// </summary>
public class SectorFlowEdge
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Năm hiệu lực của luồng biến động.</summary>
    public int Year { get; set; }

    /// <summary>Mã ngành của dòng chảy.</summary>
    [Required, MaxLength(32)]
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Mã phân ngành cụ thể (tùy chọn để lọc tầng 2 trên bản đồ).</summary>
    [MaxLength(48)]
    public string? SubIndustryCode { get; set; }

    /// <summary>Mã địa bàn khởi nguồn dòng chảy.</summary>
    [Required, MaxLength(64)]
    public string SourceGeoCode { get; set; } = string.Empty;

    /// <summary>Mã địa bàn đích tiếp nhận dòng chảy.</summary>
    [Required, MaxLength(64)]
    public string TargetGeoCode { get; set; } = string.Empty;

    /// <summary>Vĩ độ điểm xuất phát.</summary>
    public double SourceLat { get; set; }

    /// <summary>Kinh độ điểm xuất phát.</summary>
    public double SourceLng { get; set; }

    /// <summary>Vĩ độ điểm đích.</summary>
    public double TargetLat { get; set; }

    /// <summary>Kinh độ điểm đích.</summary>
    public double TargetLng { get; set; }

    /// <summary>Cường độ luồng chảy (thang 0 - 100).</summary>
    public double FlowIntensity { get; set; }

    /// <summary>Quy mô giá trị luân chuyển (tỷ USD).</summary>
    public double VolumeBillionUsd { get; set; }

    /// <summary>Tốc độ tăng trưởng lưu lượng (%).</summary>
    public double GrowthRatePct { get; set; }

    /// <summary>Nhãn mô tả hướng luồng.</summary>
    [MaxLength(200)]
    public string DirectionLabel { get; set; } = string.Empty;

    /// <summary>Diễn giải tác động kinh tế của tuyến luồng này.</summary>
    [MaxLength(600)]
    public string Narrative { get; set; } = string.Empty;

    /// <summary>Biến động quy mô (%) so với mốc cơ sở 2026 (tính động theo năm dự báo, không lưu cột DB).</summary>
    [NotMapped]
    public double VolumeChangePctVs2026 { get; set; }

    /// <summary>Trạng thái dịch chuyển cấu trúc: EMERGING_2036 | SURGING | STABLE | DECLINING.</summary>
    [NotMapped]
    public string ShiftStatus { get; set; } = "STABLE";

    /// <summary>Nhãn tiếng Việt trạng thái dịch chuyển cấu trúc.</summary>
    [NotMapped]
    public string ShiftStatusLabelVi { get; set; } = "Ổn định";

    /// <summary>Quy mô tham chiếu năm 2026 (tỷ USD) để đối chiếu trực tiếp.</summary>
    [NotMapped]
    public double Baseline2026VolumeUsdBn { get; set; }

    /// <summary>Nhận định tác động trực tiếp của tuyến luồng lên nhóm ngành Dịch vụ.</summary>
    [NotMapped]
    public string ServiceImpactNote { get; set; } = string.Empty;

    /// <summary>Luận điểm địa chính trị, nguyên thủ, đối thủ &amp; cơ chế bù đắp cho năm dự báo 2027–2036.</summary>
    [NotMapped]
    public string GeopoliticalThesis { get; set; } = string.Empty;

    /// <summary>Phân rã minh bạch các nhân tố cấu thành % biến động dự báo 2027–2036.</summary>
    [NotMapped]
    public FlowProjectionBreakdownDto? ProjectionBreakdown { get; set; }
}

/// <summary>
/// Thực thể ghi nhận quy luật bảo toàn chuyển dịch: một ngành suy giảm/thay đổi luôn được thay thế bởi ngành mới, kèm bằng chứng liên kết thực.
/// </summary>
public class IndustryTransition
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Mã địa bàn xảy ra chuyển đổi.</summary>
    [Required, MaxLength(64)]
    public string GeoCode { get; set; } = string.Empty;

    /// <summary>Năm bắt đầu dịch chuyển.</summary>
    public int FromYear { get; set; }

    /// <summary>Năm hoàn tất hoặc mốc đích chuyển đổi.</summary>
    public int ToYear { get; set; }

    /// <summary>Mã nhóm ngành cũ suy giảm/tái cấu trúc.</summary>
    [Required, MaxLength(32)]
    public string FromSectorCode { get; set; } = string.Empty;

    /// <summary>Mã phân ngành cũ (tùy chọn).</summary>
    [MaxLength(48)]
    public string? FromSubIndustryCode { get; set; }

    /// <summary>Tên ngành cũ bằng tiếng Việt.</summary>
    [Required, MaxLength(180)]
    public string FromIndustryName { get; set; } = string.Empty;

    /// <summary>Mã nhóm ngành mới thay thế.</summary>
    [Required, MaxLength(32)]
    public string ToSectorCode { get; set; } = string.Empty;

    /// <summary>Mã phân ngành mới thay thế (tùy chọn).</summary>
    [MaxLength(48)]
    public string? ToSubIndustryCode { get; set; }

    /// <summary>Tên ngành mới thay thế bằng tiếng Việt.</summary>
    [Required, MaxLength(180)]
    public string ToIndustryName { get; set; } = string.Empty;

    /// <summary>Loại hình chuyển đổi: Thay thế công nghệ | Chuyển dịch chuỗi cung ứng | Định hướng chính sách | Chuyển đổi xanh.</summary>
    [Required, MaxLength(64)]
    public string SubstitutionType { get; set; } = "Thay thế công nghệ";

    /// <summary>Tỷ lệ dòng vốn dịch chuyển sang ngành thay thế (%).</summary>
    public double CapitalShiftPct { get; set; }

    /// <summary>Tỷ lệ lao động tái phân bổ sang ngành mới (%).</summary>
    public double WorkforceShiftPct { get; set; }

    /// <summary>Giải thích chi tiết cơ chế thay thế kinh tế.</summary>
    [MaxLength(900)]
    public string Mechanism { get; set; } = string.Empty;

    /// <summary>Tiêu đề báo cáo / tài liệu bằng chứng thực chứng.</summary>
    [Required, MaxLength(240)]
    public string EvidenceTitle { get; set; } = string.Empty;

    /// <summary>Đường dẫn URL công khai dẫn tới nguồn bằng chứng (World Bank, IMF, IEA, OECD, WEF, UNCTAD, WHO, GSO...).</summary>
    [Required, MaxLength(500)]
    public string EvidenceUrl { get; set; } = string.Empty;

    /// <summary>Khuyến nghị hành động đón đầu tương lai cho nhà đầu tư/doanh nghiệp.</summary>
    [MaxLength(600)]
    public string FutureActionAdvice { get; set; } = string.Empty;

    /// <summary>Nhịp lặp lịch sử hiện tại/tương lai (2026–2036) phản chiếu quy luật chuyển dịch của giai đoạn này.</summary>
    [MaxLength(600)]
    public string ModernAnalog { get; set; } = string.Empty;
}

/// <summary>
/// Hồ sơ tri thức kinh tế toàn văn (Knowledge Dossier) lưu trữ phân tích đa chiều phục vụ đọc hiểu ngữ nghĩa.
/// </summary>
public class EconomicKnowledgeDoc
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Tiêu đề hồ sơ / báo cáo kinh tế.</summary>
    [Required, MaxLength(260)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Trụ cột tri thức (Lịch sử &amp; Chu kỳ | Kinh tế &amp; Tài chính | Hạ tầng &amp; Công nghiệp | Công nghệ &amp; AI | Năng lượng &amp; Y tế | Việt Nam &amp; ASEAN).</summary>
    [Required, MaxLength(120)]
    public string DomainPillar { get; set; } = "Kinh tế & Tài chính";

    /// <summary>Thời kỳ lịch sử (Cổ đại | Trung đại | Cận đại | Hiện đại | Tương lai 10 năm).</summary>
    [MaxLength(64)]
    public string Era { get; set; } = "Hiện đại";

    /// <summary>Khoảng năm bao phủ (ví dụ: "2020–2036" hoặc "-3000–500").</summary>
    [MaxLength(64)]
    public string YearRange { get; set; } = "2024–2036";

    /// <summary>Năm neo đại diện.</summary>
    public int Year { get; set; }

    /// <summary>Mã địa bàn liên quan.</summary>
    [Required, MaxLength(64)]
    public string GeoCode { get; set; } = "VN";

    /// <summary>Mã nhóm ngành liên quan chính.</summary>
    [Required, MaxLength(32)]
    public string SectorCode { get; set; } = "ECONOMY";

    /// <summary>Toàn văn phân tích ngữ nghĩa kinh tế (không cắt xén theo keyword).</summary>
    [Required, MaxLength(4000)]
    public string FullNarrative { get; set; } = string.Empty;

    /// <summary>Các động lực cầu (Demand Drivers) thúc đẩy tăng trưởng.</summary>
    [MaxLength(1000)]
    public string DemandDrivers { get; set; } = string.Empty;

    /// <summary>Cơ chế luân chuyển dòng vốn và tín dụng.</summary>
    [MaxLength(1000)]
    public string CapitalFlowMechanism { get; set; } = string.Empty;

    /// <summary>Bối cảnh chính sách vĩ mô và thể chế.</summary>
    [MaxLength(1000)]
    public string PolicyContext { get; set; } = string.Empty;

    /// <summary>Tóm tắt xu hướng kinh tế thế giới đối chiếu.</summary>
    [MaxLength(1000)]
    public string GlobalTrendSummary { get; set; } = string.Empty;

    /// <summary>Danh sách phân ngành chịu tác động trực tiếp.</summary>
    [MaxLength(600)]
    public string AffectedSubIndustries { get; set; } = string.Empty;

    /// <summary>Các cơ hội ngành mới nổi được nhận diện từ toàn văn hồ sơ.</summary>
    [MaxLength(800)]
    public string EmergingOpportunities { get; set; } = string.Empty;

    /// <summary>Tên tổ chức phát hành bằng chứng (World Bank, IMF, WEF, IEA, OECD, UNCTAD...).</summary>
    [Required, MaxLength(160)]
    public string EvidenceSource { get; set; } = string.Empty;

    /// <summary>URL công khai dẫn tới nguồn tài liệu bằng chứng.</summary>
    [Required, MaxLength(500)]
    public string EvidenceUrl { get; set; } = string.Empty;
}

/// <summary>
/// Từ khóa kinh tế được trích xuất và đo động lượng tăng trưởng từ kho tri thức.
/// </summary>
public class ExtractedKeyword
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Từ khóa kinh tế / công nghệ chuẩn hóa.</summary>
    [Required, MaxLength(120)]
    public string Keyword { get; set; } = string.Empty;

    /// <summary>Mã địa bàn gắn với từ khóa.</summary>
    [Required, MaxLength(64)]
    public string GeoCode { get; set; } = "VN";

    /// <summary>Năm ghi nhận từ khóa.</summary>
    public int Year { get; set; }

    /// <summary>Tần suất xuất hiện trong kho tri thức.</summary>
    public int Frequency { get; set; }

    /// <summary>Động lượng tăng trưởng xuất hiện (%).</summary>
    public double GrowthMomentumPct { get; set; }

    /// <summary>Điểm sắc thái tích cực/tiêu cực (-100 đến +100).</summary>
    public double SentimentScore { get; set; }

    /// <summary>Mã phân ngành cụ thể liên kết với từ khóa này.</summary>
    [MaxLength(48)]
    public string? LinkedSubIndustryCode { get; set; }

    /// <summary>Mã tài liệu nguồn đã sinh từ khóa.</summary>
    public int SourceDocId { get; set; }
}

/// <summary>
/// Tín hiệu ngành mới nổi được tổng hợp từ cụm từ khóa tăng trưởng cao.
/// </summary>
public class EmergingIndustrySignal
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Tên ngành mới nổi được phát hiện.</summary>
    [Required, MaxLength(180)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Mã nhóm ngành cha.</summary>
    [Required, MaxLength(32)]
    public string ParentSectorCode { get; set; } = "SCIENCE";

    /// <summary>Chuỗi JSON danh sách từ khóa kích hoạt tín hiệu.</summary>
    [Required, MaxLength(800)]
    public string TriggerKeywordsJson { get; set; } = "[]";

    /// <summary>Mã địa bàn phát hiện tín hiệu.</summary>
    [Required, MaxLength(64)]
    public string GeoCode { get; set; } = "VN";

    /// <summary>Năm phát hiện tín hiệu.</summary>
    public int DetectedYear { get; set; }

    /// <summary>Giai đoạn: Emerging | Growing | EarlyScale.</summary>
    [MaxLength(32)]
    public string MaturityStage { get; set; } = "Emerging";

    /// <summary>Tốc độ tăng trưởng kép 10 năm kỳ vọng (CAGR %).</summary>
    public double TenYearCagrPct { get; set; }

    /// <summary>Độ tin cậy của tín hiệu (0 - 100).</summary>
    public double ConfidenceScore { get; set; }

    /// <summary>Lộ trình hành động đón đầu ngành mới nổi.</summary>
    [MaxLength(700)]
    public string ActionablePath { get; set; } = string.Empty;

    /// <summary>Đường dẫn tài liệu bằng chứng.</summary>
    [Required, MaxLength(500)]
    public string EvidenceUrl { get; set; } = string.Empty;
}

/// <summary>
/// Sự kiện lịch sử và cột mốc dự báo vĩ mô từ thời Cổ đại đến 2036.
/// </summary>
public class HistoricalMacroEvent
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Năm xảy ra cột mốc (hỗ trợ năm âm TCN).</summary>
    public int Year { get; set; }

    /// <summary>Thời kỳ lịch sử: Cổ đại, Trung đại, Cận đại, Hiện đại, Tương lai 10 năm.</summary>
    [Required, MaxLength(64)]
    public string Era { get; set; } = string.Empty;

    /// <summary>Mã địa bàn gắn liền với sự kiện.</summary>
    [Required, MaxLength(64)]
    public string GeoCode { get; set; } = string.Empty;

    /// <summary>Mã ngành chịu tác động hoặc khởi phát chính.</summary>
    [Required, MaxLength(32)]
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Tiêu đề sự kiện bằng tiếng Việt.</summary>
    [Required, MaxLength(240)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Phân tích tác động của sự kiện lên Ngành Dịch vụ.</summary>
    [MaxLength(800)]
    public string ImpactOnServices { get; set; } = string.Empty;

    /// <summary>Mức độ ảnh hưởng (thang 1 - 5).</summary>
    public int Severity { get; set; }
}

/// <summary>
/// Nhật ký các phiên quét tri thức từ World Bank API, bộ máy nội suy vĩ mô hoặc nạp JSON/văn bản tùy chỉnh.
/// </summary>
public class ScanJobLog
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Tên nguồn quét tri thức.</summary>
    [Required, MaxLength(120)]
    public string SourceName { get; set; } = string.Empty;

    /// <summary>Thời điểm bắt đầu quét (UTC).</summary>
    public DateTime StartedAtUtc { get; set; }

    /// <summary>Thời điểm kết thúc quét (UTC).</summary>
    public DateTime FinishedAtUtc { get; set; }

    /// <summary>Số bản ghi mới được thêm vào cơ sở dữ liệu.</summary>
    public int RecordsInserted { get; set; }

    /// <summary>Số bản ghi hiện có được cập nhật.</summary>
    public int RecordsUpdated { get; set; }

    /// <summary>Trạng thái phiên quét: Success, PartialFallback, FallbackCalibrated, Failed.</summary>
    [Required, MaxLength(32)]
    public string Status { get; set; } = "Success";

    /// <summary>Nguồn kích hoạt phiên quét (Manual, BaselineSeed, Auto-Scheduled (6h)).</summary>
    [MaxLength(64)]
    public string Trigger { get; set; } = "Manual";

    /// <summary>Thông điệp chi tiết kết quả phiên quét.</summary>
    [MaxLength(1000)]
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Sản phẩm, hàng hóa hoặc dịch vụ kinh tế cụ thể gắn với chuỗi giá trị, dòng chảy thương mại và cơ hội đầu tư.
/// </summary>
public class EconomicProduct
{
    /// <summary>Khóa chính tự tăng.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>Mã định danh duy nhất của sản phẩm/hàng hóa (ví dụ: AI-GPU-H100, EV-LFP-BAT, AG-RICE-ST25).</summary>
    [Required, MaxLength(48)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm/dịch vụ bằng tiếng Việt.</summary>
    [Required, MaxLength(180)]
    public string NameVi { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm/dịch vụ bằng tiếng Anh chuẩn quốc tế.</summary>
    [Required, MaxLength(180)]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Mã HS Code hải quan quốc tế hoặc mã phân loại dịch vụ.</summary>
    [MaxLength(32)]
    public string HsCode { get; set; } = string.Empty;

    /// <summary>Mã nhóm ngành cấp 1 (ECONOMY, SCIENCE, INDUSTRY, ENERGY, SERVICES, HEALTHCARE, AGRICULTURE, CONSTRUCTION).</summary>
    [Required, MaxLength(32)]
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Mã phân ngành cấp 2 liên kết trực tiếp (tham chiếu SubIndustry.Code).</summary>
    [Required, MaxLength(48)]
    public string SubIndustryCode { get; set; } = string.Empty;

    /// <summary>Nhãn thời kỳ lịch sử/công nghệ (Cổ đại, Trung đại, Công nghiệp, Hiện đại 2026, Tương lai 2036).</summary>
    [Required, MaxLength(64)]
    public string EraTag { get; set; } = "Hiện đại 2026";

    /// <summary>Danh sách mã địa bàn chính phân cách bởi dấu phẩy (ví dụ: VN,US,CN,TW,VN-BN).</summary>
    [Required, MaxLength(240)]
    public string PrimaryRegions { get; set; } = "WORLD";

    /// <summary>Trung tâm sản xuất / xuất khẩu chủ lực.</summary>
    [MaxLength(140)]
    public string ExportHub { get; set; } = string.Empty;

    /// <summary>Thị trường tiêu thụ / nhập khẩu chủ lực.</summary>
    [MaxLength(140)]
    public string ImportHub { get; set; } = string.Empty;

    /// <summary>Quy mô thị trường toàn cầu ước tính (tỷ USD).</summary>
    public double MarketSizeUsdBn { get; set; }

    /// <summary>Biên lợi nhuận gộp bình quân (%).</summary>
    public double GrossMarginPct { get; set; }

    /// <summary>Tốc độ tăng trưởng kép hàng năm dự kiến 2026–2036 (CAGR %).</summary>
    public double Cagr2026To2036Pct { get; set; }

    /// <summary>Sản phẩm / công nghệ cũ mà sản phẩm này đang thay thế.</summary>
    [MaxLength(240)]
    public string ReplacesProduct { get; set; } = string.Empty;

    /// <summary>Thế hệ sản phẩm / công nghệ kế tiếp có thể thay thế trong tương lai.</summary>
    [MaxLength(240)]
    public string NextGenReplacement { get; set; } = string.Empty;

    /// <summary>Tóm tắt chuỗi giá trị từ nguyên liệu, sản xuất tới phân phối.</summary>
    [MaxLength(600)]
    public string ValueChainSummary { get; set; } = string.Empty;

    /// <summary>Cơ hội kinh doanh, thương mại điện tử hoặc đầu tư cụ thể bằng tiếng Việt.</summary>
    [Required, MaxLength(800)]
    public string ActionableOpportunityVi { get; set; } = string.Empty;

    /// <summary>Khuyến nghị đầu tư: ĐẦU TƯ MẠNH | TÍCH LŨY | THEO DÕI TOÀN CẦU | SUY GIẢM.</summary>
    [Required, MaxLength(48)]
    public string InvestmentVerdict { get; set; } = "TÍCH LŨY";

    /// <summary>Đường dẫn URL bằng chứng công khai (IEA, WSTS, UNCTAD, World Bank, FAO, WHO...).</summary>
    [Required, MaxLength(500)]
    public string EvidenceUrl { get; set; } = string.Empty;

    /// <summary>Mô tả tổng quan ngắn gọn vai trò vĩ mô của sản phẩm.</summary>
    [Required, MaxLength(800)]
    public string SummaryVi { get; set; } = string.Empty;

    /// <summary>Danh sách URL hoặc data:image SVG/PNG minh họa sản phẩm.</summary>
    public string ImageUrls { get; set; } = string.Empty;

    /// <summary>URL hoặc data:video/mp4 giới thiệu sản phẩm &amp; chuỗi giá trị.</summary>
    [MaxLength(2000)]
    public string VideoUrl { get; set; } = string.Empty;

    /// <summary>URL tài liệu PDF đặc tả kỹ thuật / hồ sơ sản phẩm.</summary>
    [MaxLength(2000)]
    public string PdfSpecUrl { get; set; } = string.Empty;
}
