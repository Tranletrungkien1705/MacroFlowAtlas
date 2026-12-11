namespace MacroFlowAtlas.Models;

/// <summary>
/// Kết quả phân tích tổng hợp Ngành Dịch vụ chịu tác động từ các ngành phi dịch vụ tại một địa bàn và năm xác định.
/// </summary>
public class ServiceImpactAnalysisDto
{
    /// <summary>Mã địa bàn được phân tích.</summary>
    public string GeoCode { get; set; } = string.Empty;

    /// <summary>Tên địa bàn được phân tích.</summary>
    public string GeoName { get; set; } = string.Empty;

    /// <summary>Năm phân tích.</summary>
    public int Year { get; set; }

    /// <summary>Điểm sức khỏe Ngành Dịch vụ tổng hợp (thang 0 - 100).</summary>
    public double ServiceHealthScore { get; set; }

    /// <summary>Tốc độ tăng trưởng YoY ước tính của Ngành Dịch vụ (%).</summary>
    public double ServiceYoYGrowthPct { get; set; }

    /// <summary>Quy mô giá trị ngành Dịch vụ tại địa bàn (tỷ USD).</summary>
    public double ServiceGdpBillionUsd { get; set; }

    /// <summary>Tỷ trọng lao động ngành Dịch vụ (%).</summary>
    public double ServiceEmploymentSharePct { get; set; }

    /// <summary>Danh sách 3 động lực thúc đẩy tích cực lớn nhất tới Dịch vụ.</summary>
    public List<SectorDriverItemDto> TopPositiveDrivers { get; set; } = new();

    /// <summary>Danh sách yếu tố rủi ro hoặc lực cản cần lưu ý đối với Dịch vụ.</summary>
    public List<SectorDriverItemDto> TopRiskFactors { get; set; } = new();

    /// <summary>Phân rã hệ số co giãn và mức đóng góp lan tỏa của toàn bộ 7 ngành phi dịch vụ.</summary>
    public List<SectorDriverItemDto> CrossSectorElasticity { get; set; } = new();

    /// <summary>Bài phân tích điều hành chuyên sâu bằng tiếng Việt.</summary>
    public string ExecutiveNarrative { get; set; } = string.Empty;

    /// <summary>Phân rã biến động 6 phân nhóm Ngành Dịch vụ dễ hiểu giai đoạn 2026 → 2031 → 2036.</summary>
    public List<ServiceSubSectorShiftDto> ServiceSubSectorShifts { get; set; } = new();
}

/// <summary>
/// Biến động cụ thể của một phân nhóm Ngành Dịch vụ giai đoạn 2026 → 2031 → 2036.
/// </summary>
public class ServiceSubSectorShiftDto
{
    public string Code { get; set; } = string.Empty;
    public string NameVi { get; set; } = string.Empty;
    public string ShortTag { get; set; } = string.Empty;
    public double Index2026 { get; set; } = 100;
    public double Index2031 { get; set; }
    public double Index2036 { get; set; }
    public double Change2026To2031Pct { get; set; }
    public double Change2026To2036Pct { get; set; }
    public string TrendStatus { get; set; } = "SURGING";
    public string PlainReasonVi { get; set; } = string.Empty;
    public string VietnamImpactVi { get; set; } = string.Empty;
    public string ActionableOpportunityVi { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#38bdf8";
}

/// <summary>
/// Chi tiết mức độ dẫn dắt và co giãn của một ngành thành phần lên Ngành Dịch vụ.
/// </summary>
public class SectorDriverItemDto
{
    /// <summary>Mã ngành nguồn tác động.</summary>
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Tên ngành nguồn tác động.</summary>
    public string SectorName { get; set; } = string.Empty;

    /// <summary>Mã màu đại diện ngành.</summary>
    public string ColorHex { get; set; } = "#38bdf8";

    /// <summary>Giá trị chỉ số ngành tại năm phân tích (0 - 1000).</summary>
    public double IndexValue { get; set; }

    /// <summary>Tăng trưởng của ngành (%).</summary>
    public double GrowthRatePct { get; set; }

    /// <summary>Hệ số co giãn truyền dẫn sang Ngành Dịch vụ.</summary>
    public double ElasticityWeight { get; set; }

    /// <summary>Điểm đóng góp ròng vào điểm sức khỏe Dịch vụ.</summary>
    public double ContributionScore { get; set; }

    /// <summary>Nhận định ngắn gọn về cơ chế tác động của ngành này lên Dịch vụ.</summary>
    public string DriverInsight { get; set; } = string.Empty;
}

/// <summary>
/// Dữ liệu chuỗi thời gian lịch sử kết hợp dự báo 10 năm (2027-2036) với dải tin cậy P10-P90.
/// </summary>
public class ForecastSeriesResponseDto
{
    /// <summary>Mã địa bàn.</summary>
    public string GeoCode { get; set; } = string.Empty;

    /// <summary>Tên địa bàn.</summary>
    public string GeoName { get; set; } = string.Empty;

    /// <summary>Mã ngành.</summary>
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Tên ngành.</summary>
    public string SectorName { get; set; } = string.Empty;

    /// <summary>Kịch bản dự báo đang áp dụng: baseline, optimistic, stress.</summary>
    public string Scenario { get; set; } = "baseline";

    /// <summary>Mô tả giả định của kịch bản dự báo.</summary>
    public string ScenarioDescription { get; set; } = string.Empty;

    /// <summary>Tốc độ tăng trưởng kép hàng năm (CAGR %) giai đoạn 2027-2036.</summary>
    public double ForecastCagrPct { get; set; }

    /// <summary>Danh sách các điểm dữ liệu lịch sử và dự báo theo trình tự thời gian.</summary>
    public List<ForecastPointDto> Points { get; set; } = new();
}

/// <summary>
/// Một điểm quan sát hoặc dự báo trong chuỗi thời gian 10 năm.
/// </summary>
public class ForecastPointDto
{
    /// <summary>Năm quan sát hoặc dự báo.</summary>
    public int Year { get; set; }

    /// <summary>Giá trị chỉ số trung vị (P50).</summary>
    public double IndexValue { get; set; }

    /// <summary>Quy mô giá trị GDP ngành (tỷ USD).</summary>
    public double GdpBillionUsd { get; set; }

    /// <summary>Tốc độ tăng trưởng năm (%).</summary>
    public double GrowthRatePct { get; set; }

    /// <summary>Biên tin cậy dưới P10.</summary>
    public double P10 { get; set; }

    /// <summary>Biên tin cậy trung vị P50.</summary>
    public double P50 { get; set; }

    /// <summary>Biên tin cậy trên P90.</summary>
    public double P90 { get; set; }

    /// <summary>Điểm tác động sang Ngành Dịch vụ.</summary>
    public double ServiceImpactScore { get; set; }

    /// <summary>Cờ xác định điểm thuộc giai đoạn dự báo (2027-2036).</summary>
    public bool IsForecast { get; set; }
}

/// <summary>
/// Báo cáo khuyến nghị đầu tư và phân tích hiệu ứng lấn át chính sách (Crowding-Out) cho từng phân ngành cụ thể.
/// </summary>
public class InvestmentAdvisorResponseDto
{
    /// <summary>Mã địa bàn được đánh giá.</summary>
    public string GeoCode { get; set; } = string.Empty;

    /// <summary>Tên địa bàn được đánh giá.</summary>
    public string GeoName { get; set; } = string.Empty;

    /// <summary>Năm đánh giá.</summary>
    public int Year { get; set; }

    /// <summary>Kịch bản áp dụng.</summary>
    public string Scenario { get; set; } = "baseline";

    /// <summary>Trọng tâm chính sách vĩ mô của địa bàn (ví dụ: Đầu tư công hạ tầng, KCN, Siết tín dụng đầu cơ).</summary>
    public string PolicyFocusSummary { get; set; } = string.Empty;

    /// <summary>Danh sách phân ngành NÊN ĐẦU TƯ (điểm hấp dẫn cao, hưởng lợi cộng hưởng chính sách).</summary>
    public List<SubIndustryAdviceDto> TopInvest { get; set; } = new();

    /// <summary>Danh sách phân ngành THEO DÕI (trung tính hoặc cần chọn lọc phân khúc ngách).</summary>
    public List<SubIndustryAdviceDto> WatchList { get; set; } = new();

    /// <summary>Danh sách phân ngành TRÁNH / BỊ LẤN ÁT (bị hút vốn hoặc siết hành lang pháp lý).</summary>
    public List<SubIndustryAdviceDto> AvoidList { get; set; } = new();

    /// <summary>Lộ trình hành động 1 - 3 năm cho nhà đầu tư / doanh nghiệp.</summary>
    public string Roadmap1To3Years { get; set; } = string.Empty;

    /// <summary>Lộ trình định vị 3 - 10 năm đón đầu xu hướng 2036.</summary>
    public string Roadmap3To10Years { get; set; } = string.Empty;
}

/// <summary>
/// Chi tiết đánh giá đầu tư của một phân ngành cụ thể.
/// </summary>
public class SubIndustryAdviceDto
{
    /// <summary>Mã phân ngành.</summary>
    public string SubIndustryCode { get; set; } = string.Empty;

    /// <summary>Tên phân ngành tiếng Việt.</summary>
    public string SubIndustryName { get; set; } = string.Empty;

    /// <summary>Mã nhóm ngành cha.</summary>
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Giai đoạn trưởng thành.</summary>
    public string MaturityStage { get; set; } = string.Empty;

    /// <summary>Biên lợi nhuận gộp kỳ vọng (%).</summary>
    public double AvgMarginPct { get; set; }

    /// <summary>Tốc độ tăng trưởng dự kiến (%).</summary>
    public double GrowthRatePct { get; set; }

    /// <summary>Điểm đầu tư tổng hợp (0 - 100).</summary>
    public double InvestmentScore { get; set; }

    /// <summary>Điểm quỹ đạo kinh tế - công nghệ toàn cầu (0 - 100), phản ánh xu thế thế giới độc lập với độ trễ luật nội địa.</summary>
    public double GlobalTrajectoryScore { get; set; }

    /// <summary>Điểm hỗ trợ hoặc điều tiết từ chính sách (-100 đến +100).</summary>
    public double PolicySupportScore { get; set; }

    /// <summary>Ghi chú trung lập về giai đoạn phát triển thực tế tại địa bàn.</summary>
    public string LocalMaturityNote { get; set; } = string.Empty;

    /// <summary>Rủi ro bị lấn át nguồn lực (Thấp | Trung bình | Cao).</summary>
    public string CrowdingOutRisk { get; set; } = string.Empty;

    /// <summary>Khuyến nghị: NÊN ĐẦU TƯ | THEO DÕI TOÀN CẦU | THEO DÕI | TRÁNH / CHUYỂN ĐỔI.</summary>
    public string Recommendation { get; set; } = string.Empty;

    /// <summary>Luận giải chi tiết tác động cộng hưởng, quỹ đạo toàn cầu hoặc chuyển đổi.</summary>
    public string Rationale { get; set; } = string.Empty;
}

/// <summary>
/// Kết quả truy vấn toàn bộ hồ sơ tri thức kinh tế (Knowledge Dossiers) theo trụ cột, vùng và thời kỳ.
/// </summary>
public class DossierListResponseDto
{
    /// <summary>Tổng số hồ sơ phù hợp.</summary>
    public int TotalDossiers { get; set; }

    /// <summary>Danh sách các trụ cột tri thức đang có.</summary>
    public List<string> AvailablePillars { get; set; } = new();

    /// <summary>Danh sách hồ sơ tri thức toàn văn.</summary>
    public List<EconomicKnowledgeDoc> Dossiers { get; set; } = new();

    /// <summary>Danh sách tín hiệu ngành mới nổi liên quan.</summary>
    public List<EmergingIndustrySignal> EmergingSignals { get; set; } = new();
}

/// <summary>
/// Yêu cầu đọc hiểu toàn văn một báo cáo/bài viết kinh tế mới (không phụ thuộc danh sách keyword cứng).
/// </summary>
public class FullTextComprehensionRequest
{
    /// <summary>Tiêu đề bài báo cáo hoặc nhận định kinh tế.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Trụ cột tri thức (tùy chọn; tự suy luận nếu bỏ trống).</summary>
    public string DomainPillar { get; set; } = string.Empty;

    /// <summary>Tên tổ chức / nguồn phát hành.</summary>
    public string EvidenceSource { get; set; } = "Báo cáo Kinh tế Mở";

    /// <summary>Đường dẫn URL công khai dẫn tới nguồn.</summary>
    public string EvidenceUrl { get; set; } = "https://www.worldbank.org/en/country/vietnam";

    /// <summary>Mã địa bàn áp dụng.</summary>
    public string GeoCode { get; set; } = "VN";

    /// <summary>Năm số liệu chính.</summary>
    public int Year { get; set; } = 2026;

    /// <summary>Toàn văn nội dung báo cáo để bộ máy đọc hiểu ngữ nghĩa trích xuất động lực và cơ hội.</summary>
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// Kết quả phân tích đọc hiểu toàn văn hồ sơ kinh tế vừa nạp vào hệ thống.
/// </summary>
public class FullTextComprehensionResultDto
{
    /// <summary>Hồ sơ tri thức toàn văn vừa được lưu trữ.</summary>
    public EconomicKnowledgeDoc Dossier { get; set; } = new();

    /// <summary>Các tín hiệu ngành mới nổi được tổng hợp từ phân tích toàn văn.</summary>
    public List<EmergingIndustrySignal> SynthesizedSignals { get; set; } = new();
}

/// <summary>
/// Kết quả truy vấn từ khóa kinh tế đã chắt lọc kèm tài liệu bằng chứng liên kết.
/// </summary>
public class KeywordRadarResponseDto
{
    /// <summary>Tổng số tài liệu tri thức hiện có.</summary>
    public int TotalDocuments { get; set; }

    /// <summary>Danh sách từ khóa xếp hạng theo động lượng tăng trưởng.</summary>
    public List<KeywordItemDto> Keywords { get; set; } = new();

    /// <summary>Danh sách tài liệu tri thức liên quan.</summary>
    public List<EconomicKnowledgeDoc> Documents { get; set; } = new();
}

/// <summary>
/// Một từ khóa kinh tế kèm liên kết bằng chứng và phân ngành thụ hưởng.
/// </summary>
public class KeywordItemDto
{
    /// <summary>Id từ khóa.</summary>
    public int Id { get; set; }

    /// <summary>Nội dung từ khóa.</summary>
    public string Keyword { get; set; } = string.Empty;

    /// <summary>Mã địa bàn.</summary>
    public string GeoCode { get; set; } = string.Empty;

    /// <summary>Năm ghi nhận.</summary>
    public int Year { get; set; }

    /// <summary>Tần suất xuất hiện.</summary>
    public int Frequency { get; set; }

    /// <summary>Động lượng tăng trưởng (%).</summary>
    public double GrowthMomentumPct { get; set; }

    /// <summary>Sắc thái (-100..+100).</summary>
    public double SentimentScore { get; set; }

    /// <summary>Mã phân ngành liên kết.</summary>
    public string? LinkedSubIndustryCode { get; set; }

    /// <summary>URL tài liệu gốc sinh từ khóa.</summary>
    public string EvidenceUrl { get; set; } = string.Empty;

    /// <summary>Tiêu đề tài liệu gốc.</summary>
    public string DocumentTitle { get; set; } = string.Empty;
}

/// <summary>
/// Yêu cầu nạp và chắt lọc bài viết / báo cáo kinh tế mới vào hệ thống tri thức.
/// </summary>
public class KnowledgeArticleIngestRequest
{
    /// <summary>Tiêu đề bài phân tích hoặc báo cáo.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Tên nguồn phát hành (World Bank, IMF, CafeF, VnEconomy...).</summary>
    public string SourceName { get; set; } = "Báo cáo Kinh tế";

    /// <summary>Đường dẫn URL bằng chứng công khai.</summary>
    public string EvidenceUrl { get; set; } = "https://www.worldbank.org/en/country/vietnam";

    /// <summary>Mã địa bàn áp dụng.</summary>
    public string GeoCode { get; set; } = "VN";

    /// <summary>Năm số liệu của bài viết.</summary>
    public int Year { get; set; } = 2026;

    /// <summary>Nội dung văn bản bài viết/báo cáo kinh tế cần AI nội bộ chắt lọc từ khóa.</summary>
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// Kết quả trả về sau khi chắt lọc từ khóa và phát hiện ngành mới nổi từ bài kinh tế nạp vào.
/// </summary>
public class KnowledgeIngestResultDto
{
    /// <summary>Tài liệu vừa được lưu DB.</summary>
    public EconomicKnowledgeDoc Document { get; set; } = new();

    /// <summary>Danh sách từ khóa mới được bóc tách từ văn bản.</summary>
    public List<ExtractedKeyword> ExtractedKeywords { get; set; } = new();

    /// <summary>Các tín hiệu ngành mới nổi được phát hiện hoặc củng cố.</summary>
    public List<EmergingIndustrySignal> DetectedSignals { get; set; } = new();
}

/// <summary>
/// Yêu cầu tạo hoặc cập nhật hàng loạt luồng chảy từ client hoặc tiến trình nạp tri thức.
/// </summary>
public class FlowEdgeUpsertRequest
{
    /// <summary>Năm hiệu lực của luồng.</summary>
    public int Year { get; set; } = 2026;

    /// <summary>Mã ngành của luồng.</summary>
    public string SectorCode { get; set; } = "SERVICES";

    /// <summary>Mã phân ngành cụ thể (tùy chọn).</summary>
    public string? SubIndustryCode { get; set; }

    /// <summary>Mã địa bàn nguồn.</summary>
    public string SourceGeoCode { get; set; } = "VN";

    /// <summary>Mã địa bàn đích.</summary>
    public string TargetGeoCode { get; set; } = "VN-HN";

    /// <summary>Vĩ độ nguồn (tùy chọn).</summary>
    public double? SourceLat { get; set; }

    /// <summary>Kinh độ nguồn (tùy chọn).</summary>
    public double? SourceLng { get; set; }

    /// <summary>Vĩ độ đích (tùy chọn).</summary>
    public double? TargetLat { get; set; }

    /// <summary>Kinh độ đích (tùy chọn).</summary>
    public double? TargetLng { get; set; }

    /// <summary>Cường độ luồng (0 - 100).</summary>
    public double FlowIntensity { get; set; } = 75;

    /// <summary>Quy mô lưu chuyển (tỷ USD).</summary>
    public double VolumeBillionUsd { get; set; } = 12.5;

    /// <summary>Tốc độ tăng trưởng luồng (%).</summary>
    public double GrowthRatePct { get; set; } = 8.4;

    /// <summary>Nhãn hướng luồng.</summary>
    public string DirectionLabel { get; set; } = string.Empty;

    /// <summary>Diễn giải nội dung dòng chảy.</summary>
    public string Narrative { get; set; } = string.Empty;
}

/// <summary>
/// Yêu cầu kích hoạt quét dữ liệu World Bank Open Data API.
/// </summary>
public class ScannerSyncRequest
{
    /// <summary>Danh sách mã quốc gia cần quét.</summary>
    public List<string>? Countries { get; set; }

    /// <summary>Có tự động tính lại dự báo 2027-2036 sau khi đồng bộ hay không.</summary>
    public bool RecomputeForecastAfterSync { get; set; } = true;

    /// <summary>Nguồn kích hoạt phiên quét (Manual hoặc Auto-Scheduled (6h)).</summary>
    public string Trigger { get; set; } = "Manual";
}

/// <summary>
/// Trạng thái hiện tại của dịch vụ quét dữ liệu tự động World Bank API.
/// </summary>
public class ScannerStatusDto
{
    /// <summary>Trạng thái bật/tắt quét tự động theo lịch.</summary>
    public bool AutoScanEnabled { get; set; }

    /// <summary>Chu kỳ quét tự động tính theo giờ.</summary>
    public int IntervalHours { get; set; }

    /// <summary>Thời điểm hoàn thành lượt quét gần nhất (UTC).</summary>
    public DateTime? LastRunAt { get; set; }

    /// <summary>Tổng số bản ghi được thêm/cập nhật ở lượt quét gần nhất.</summary>
    public int LastRecordsUpdated { get; set; }

    /// <summary>Tổng số phiên quét đã ghi nhận trong ScanJobLogs.</summary>
    public int TotalScans { get; set; }

    /// <summary>Thời điểm dự kiến thực hiện lượt quét tự động tiếp theo (UTC).</summary>
    public DateTime? NextRunAt { get; set; }
}

/// <summary>
/// Yêu cầu nạp dữ liệu chỉ số tri thức vĩ mô dạng JSON tùy chỉnh.
/// </summary>
public class CustomKnowledgeIngestRequest
{
    /// <summary>Tên nguồn nạp dữ liệu tùy chỉnh.</summary>
    public string SourceName { get; set; } = "Custom JSON Ingest";

    /// <summary>Danh sách chỉ số cần chèn hoặc cập nhật.</summary>
    public List<CustomMetricItem> Metrics { get; set; } = new();
}

/// <summary>
/// Một bản ghi chỉ số ngành tùy chỉnh dùng để nạp qua API Scanner.
/// </summary>
public class CustomMetricItem
{
    /// <summary>Mã địa bàn.</summary>
    public string GeoCode { get; set; } = "VN";

    /// <summary>Mã ngành.</summary>
    public string SectorCode { get; set; } = "SERVICES";

    /// <summary>Năm số liệu.</summary>
    public int Year { get; set; } = 2026;

    /// <summary>Giá trị chỉ số (0 - 1000).</summary>
    public double IndexValue { get; set; }

    /// <summary>Quy mô GDP ngành (tỷ USD).</summary>
    public double GdpBillionUsd { get; set; }

    /// <summary>Tăng trưởng năm (%).</summary>
    public double GrowthRatePct { get; set; }

    /// <summary>Tỷ trọng lao động (%).</summary>
    public double EmploymentSharePct { get; set; }

    /// <summary>Ghi chú nguồn.</summary>
    public string SourceNote { get; set; } = "Custom Ingest";
}

/// <summary>
/// Yêu cầu tính lại dự báo 10 năm (2027-2036) và lưu xuống DB.
/// </summary>
public class RecomputeForecastRequest
{
    /// <summary>Mã địa bàn (null để tính cho các nút trọng điểm).</summary>
    public string? GeoCode { get; set; }

    /// <summary>Kịch bản áp dụng khi lưu dự báo: baseline, optimistic, stress.</summary>
    public string Scenario { get; set; } = "baseline";
}

/// <summary>
/// Thông tin tóm tắt một sản phẩm gắn trên luồng chảy hoặc thẻ địa bàn.
/// </summary>
public class ProductMiniDto
{
    /// <summary>Mã sản phẩm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm tiếng Việt.</summary>
    public string NameVi { get; set; } = string.Empty;

    /// <summary>Mã HS Code.</summary>
    public string HsCode { get; set; } = string.Empty;

    /// <summary>Mã ngành cấp 1.</summary>
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Tốc độ tăng trưởng kép 2026–2036 (%).</summary>
    public double Cagr2026To2036Pct { get; set; }

    /// <summary>Quy mô thị trường (tỷ USD).</summary>
    public double MarketSizeUsdBn { get; set; }

    /// <summary>Biên lợi nhuận gộp (%).</summary>
    public double GrossMarginPct { get; set; }

    /// <summary>Khuyến nghị đầu tư.</summary>
    public string InvestmentVerdict { get; set; } = string.Empty;
}

/// <summary>
/// Cạnh dòng chảy vĩ mô được làm giàu với danh sách sản phẩm cụ thể lưu chuyển trên tuyến.
/// </summary>
public class EnrichedFlowEdgeDto
{
    /// <summary>Id cạnh dòng chảy.</summary>
    public int Id { get; set; }

    /// <summary>Năm hiệu lực.</summary>
    public int Year { get; set; }

    /// <summary>Mã nhóm ngành.</summary>
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Mã phân ngành cụ thể.</summary>
    public string? SubIndustryCode { get; set; }

    /// <summary>Mã địa bàn nguồn.</summary>
    public string SourceGeoCode { get; set; } = string.Empty;

    /// <summary>Mã địa bàn đích.</summary>
    public string TargetGeoCode { get; set; } = string.Empty;

    /// <summary>Vĩ độ nguồn.</summary>
    public double SourceLat { get; set; }

    /// <summary>Kinh độ nguồn.</summary>
    public double SourceLng { get; set; }

    /// <summary>Vĩ độ đích.</summary>
    public double TargetLat { get; set; }

    /// <summary>Kinh độ đích.</summary>
    public double TargetLng { get; set; }

    /// <summary>Cường độ dòng chảy (0–100).</summary>
    public double FlowIntensity { get; set; }

    /// <summary>Quy mô giá trị luân chuyển (tỷ USD).</summary>
    public double VolumeBillionUsd { get; set; }

    /// <summary>Tăng trưởng lưu lượng (%).</summary>
    public double GrowthRatePct { get; set; }

    /// <summary>Nhãn hướng dòng chảy.</summary>
    public string DirectionLabel { get; set; } = string.Empty;

    /// <summary>Diễn giải kinh tế tuyến luồng.</summary>
    public string Narrative { get; set; } = string.Empty;

    /// <summary>Phân loại bản chất dòng chảy: FDI_CAPITAL | INFRASTRUCTURE | TECH_AI | TRADE_GOODS.</summary>
    public string FlowType { get; set; } = "TRADE_GOODS";

    /// <summary>Nhãn tiếng Việt phân loại dòng chảy.</summary>
    public string FlowTypeLabelVi { get; set; } = "Thương mại & Năng lượng";

    /// <summary>Các sản phẩm/hàng hóa tiêu biểu đang dịch chuyển dọc hành lang này.</summary>
    public List<ProductMiniDto> FeaturedProducts { get; set; } = new();

    /// <summary>Đường dẫn hành chính đầy đủ nơi xuất phát dòng vốn/hàng hóa.</summary>
    public string SourceAdminPath { get; set; } = string.Empty;

    /// <summary>Đường dẫn hành chính đầy đủ tới tận Xã/Phường/KCN đích nhận dòng chảy.</summary>
    public string TargetAdminPath { get; set; } = string.Empty;

    /// <summary>Tên Tỉnh/Bang đích nhận dòng chảy.</summary>
    public string TargetProvinceName { get; set; } = string.Empty;

    /// <summary>Tên Quận/Huyện/Thành phố đích nhận dòng chảy.</summary>
    public string TargetDistrictName { get; set; } = string.Empty;

    /// <summary>Tên Xã/Phường/KCN/Đặc khu đích nhận dòng chảy.</summary>
    public string TargetWardName { get; set; } = string.Empty;

    /// <summary>Mã đơn vị hành chính Xã/Phường đích.</summary>
    public string TargetWardCode { get; set; } = string.Empty;

    /// <summary>Vĩ độ thực của Xã/Phường/KCN đích.</summary>
    public double TargetWardLat { get; set; }

    /// <summary>Kinh độ thực của Xã/Phường/KCN đích.</summary>
    public double TargetWardLng { get; set; }

    /// <summary>Kênh truyền dẫn tiền tệ &amp; cơ chế huy động vốn cụ thể trên tuyến.</summary>
    public string MoneyFlowChannel { get; set; } = string.Empty;

    /// <summary>Tác động tái cấu trúc tổ chức, mô hình doanh nghiệp &amp; nhân lực do dòng vốn tạo ra.</summary>
    public string OrgRestructuringShift { get; set; } = string.Empty;

    /// <summary>Tiêu đề bài báo / báo cáo kinh tế gốc làm dẫn chứng cho luồng chảy.</summary>
    public string EvidenceArticleTitle { get; set; } = string.Empty;

    /// <summary>Tên cơ quan / báo chí uy tín phát hành bài báo (World Bank, IMF, WTO, UNCTAD, BIS, NSO, VnExpress, CafeF...).</summary>
    public string EvidenceSourceName { get; set; } = string.Empty;

    /// <summary>Nhãn xác thực độ tin cậy nguồn bài báo.</summary>
    public string EvidenceSourceBadge { get; set; } = string.Empty;

    /// <summary>URL HTTPS thật đã kiểm chứng dẫn thẳng tới bài báo / báo cáo gốc.</summary>
    public string EvidenceArticleUrl { get; set; } = string.Empty;

    /// <summary>Mô tả chi tiết nội dung bài báo (2–4 câu giàu số liệu bối cảnh kinh tế &amp; dòng vốn).</summary>
    public string EvidenceArticleSummary { get; set; } = string.Empty;

    /// <summary>Khối "Điều rút ra &amp; Tác động thực tế" (2–3 gạch đầu dòng súc tích về cơ hội/rủi ro ngành &amp; dòng vốn).</summary>
    public List<string> KeyTakeaways { get; set; } = new();

    /// <summary>Biến động quy mô (%) so với mốc cơ sở năm 2026.</summary>
    public double VolumeChangePctVs2026 { get; set; }

    /// <summary>Quy mô tham chiếu năm 2026 (tỷ USD).</summary>
    public double Baseline2026VolumeUsdBn { get; set; }

    /// <summary>Trạng thái dịch chuyển cấu trúc: EMERGING_2036 | SURGING | STABLE | DECLINING.</summary>
    public string ShiftStatus { get; set; } = "STABLE";

    /// <summary>Nhãn tiếng Việt trạng thái dịch chuyển cấu trúc.</summary>
    public string ShiftStatusLabelVi { get; set; } = "Ổn định";

    /// <summary>Nhận định dễ hiểu về tác động của tuyến luồng lên nhóm ngành Dịch vụ giai đoạn 2026–2036.</summary>
    public string ServiceImpactNote { get; set; } = string.Empty;

    /// <summary>Luận điểm địa chính trị song phương (Nguyên thủ A ↔ Nguyên thủ B, đối thủ, bù đắp &amp; niềm tin) cho năm dự báo.</summary>
    public string GeopoliticalThesis { get; set; } = string.Empty;

    /// <summary>Phân rã từng nhân tố định lượng (Thuế quan &amp; Lãnh đạo, China+1, Bù đắp điểm yếu, Niềm tin, Sóng ngành).</summary>
    public FlowProjectionBreakdownDto? ProjectionBreakdown { get; set; }
}

/// <summary>
/// Thống kê phân bổ sản phẩm theo từng nhóm ngành.
/// </summary>
public class ProductSectorSummaryDto
{
    /// <summary>Mã nhóm ngành.</summary>
    public string SectorCode { get; set; } = string.Empty;

    /// <summary>Số lượng sản phẩm thuộc ngành.</summary>
    public int Count { get; set; }

    /// <summary>Tổng quy mô thị trường các sản phẩm trong ngành (tỷ USD).</summary>
    public double TotalMarketSizeUsdBn { get; set; }

    /// <summary>CAGR trung bình 2026–2036 (%).</summary>
    public double AvgCagrPct { get; set; }
}

/// <summary>
/// Kết quả truy vấn danh mục sản phẩm kinh tế kèm KPI tổng hợp.
/// </summary>
public class ProductCatalogResponseDto
{
    /// <summary>Tổng số sản phẩm khớp bộ lọc.</summary>
    public int TotalCount { get; set; }

    /// <summary>Tổng số sản phẩm trong toàn bộ cơ sở dữ liệu.</summary>
    public int CatalogTotalCount { get; set; }

    /// <summary>Tổng quy mô thị trường (tỷ USD) của tập sản phẩm lọc.</summary>
    public double TotalMarketSizeUsdBn { get; set; }

    /// <summary>Tốc độ tăng trưởng CAGR cao nhất (%).</summary>
    public double TopCagrPct { get; set; }

    /// <summary>Tên sản phẩm có CAGR cao nhất.</summary>
    public string TopGrowthProductName { get; set; } = string.Empty;

    /// <summary>Biên lợi nhuận gộp bình quân (%).</summary>
    public double AvgGrossMarginPct { get; set; }

    /// <summary>Phân rã theo nhóm ngành.</summary>
    public List<ProductSectorSummaryDto> SectorBreakdown { get; set; } = new();

    /// <summary>Phân rã số lượng theo khuyến nghị đầu tư.</summary>
    public Dictionary<string, int> VerdictBreakdown { get; set; } = new();

    /// <summary>Danh sách sản phẩm chi tiết.</summary>
    public List<EconomicProduct> Items { get; set; } = new();
}

/// <summary>
/// Hồ sơ chi tiết một địa bàn gồm cây phân cấp, chỉ số ngành và danh sách sản phẩm chủ lực.
/// </summary>
public class RegionDetailResponseDto
{
    /// <summary>Thông tin nút địa lý.</summary>
    public GeoNode Region { get; set; } = new();

    /// <summary>Đường dẫn phân cấp từ vùng thế giới đến địa bàn hiện tại.</summary>
    public List<GeoNode> Breadcrumb { get; set; } = new();

    /// <summary>Danh sách địa bàn con trực tiếp.</summary>
    public List<GeoNode> Children { get; set; } = new();

    /// <summary>Các sản phẩm/dịch vụ kinh tế tiêu biểu gắn với địa bàn này.</summary>
    public List<EconomicProduct> TopProducts { get; set; } = new();

    /// <summary>Chỉ số các ngành tại địa bàn ở năm truy vấn.</summary>
    public List<SectorAnnualMetric> SectorMetrics { get; set; } = new();
}

/// <summary>
/// Cơ cấu tỷ trọng và tăng trưởng của một nhóm ngành cấp 1 tại địa bàn cụ thể.
/// </summary>
public class RegionSectorBreakdownDto
{
    public string SectorCode { get; set; } = string.Empty;
    public string SectorName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#38bdf8";
    public double SharePct { get; set; }
    public double GdpBillionUsd { get; set; }
    public double GrowthRatePct { get; set; }
    public double IndexValue { get; set; }
    public double EmploymentSharePct { get; set; }
    public double ServiceImpactScore { get; set; }
}

/// <summary>
/// Chi tiết một phân ngành cấp 2 của chính quốc gia/địa bàn đang chọn.
/// </summary>
public class RegionSubIndustryDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string SectorCode { get; set; } = string.Empty;
    public string SectorName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#38bdf8";
    public double SharePct { get; set; }
    public double GrowthRatePct { get; set; }
    public double InvestmentScore { get; set; }
    public double GlobalTrajectoryScore { get; set; }
    public double PolicySupportScore { get; set; }
    public string StatusLabel { get; set; } = "Tăng trưởng";
    public string Recommendation { get; set; } = "THEO DÕI";
    public string LocalMaturityNote { get; set; } = string.Empty;
    public string Rationale { get; set; } = string.Empty;
    public string MaturityStage { get; set; } = "Growing";
    public double AvgMarginPct { get; set; }
}

/// <summary>
/// Hồ sơ công nghiệp &amp; dòng chảy toàn diện theo quốc gia/địa bàn cho API GET /api/v1/regions/{code}/industries.
/// </summary>
public class RegionIndustriesResponseDto
{
    public GeoNode Region { get; set; } = new();
    public int Year { get; set; }
    public double TotalGdpBillionUsd { get; set; }
    public double AvgGrowthRatePct { get; set; }
    public List<RegionSectorBreakdownDto> Sectors { get; set; } = new();
    public List<RegionSubIndustryDto> SubIndustries { get; set; } = new();
    public List<IndustryTransition> Transitions { get; set; } = new();
    public List<EnrichedFlowEdgeDto> OutboundFlows { get; set; } = new();
    public List<EnrichedFlowEdgeDto> InboundFlows { get; set; } = new();
    public List<EconomicProduct> TopProducts { get; set; } = new();
}

/// <summary>
/// Tỷ giá hối đoái trực tiếp so với USD từ Frankfurter / ECB.
/// </summary>
public class RealtimeFxRateDto
{
    public string Currency { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public double RatePerUsd { get; set; }
}

/// <summary>
/// Giá tài sản số toàn cầu (Global Watch trung lập) từ CoinGecko.
/// </summary>
public class RealtimeCryptoAssetDto
{
    public string Id { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double PriceUsd { get; set; }
    public double Change24hPct { get; set; }
}

/// <summary>
/// Bản tin kinh tế thế giới trực tiếp từ RSS công khai (BBC Business / World Bank).
/// </summary>
public class RealtimeNewsItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public string PublishedAt { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
}

/// <summary>
/// Gói dữ liệu Realtime Live Telemetry phát qua SignalR /hubs/macro-live và GET /api/v1/realtime/snapshot.
/// </summary>
public class RealtimeSnapshotDto
{
    public DateTime UpdatedAtUtc { get; set; }
    public string FxAsOfDate { get; set; } = string.Empty;
    public string FxSource { get; set; } = "Frankfurter (ECB)";
    public bool FxLive { get; set; }
    public bool CryptoLive { get; set; }
    public bool NewsLive { get; set; }
    public bool Throttled { get; set; }
    public int ConnectedClients { get; set; }
    public int RefreshIntervalSeconds { get; set; } = 60;
    public List<RealtimeFxRateDto> FxRates { get; set; } = new();
    public List<RealtimeCryptoAssetDto> CryptoWatch { get; set; } = new();
    public List<RealtimeNewsItemDto> News { get; set; } = new();
}

/// <summary>
/// Cấu hình bản đồ nền phía máy chủ (chỉ trả cờ trạng thái và đường dẫn proxy, tuyệt đối không lộ khóa API ra trình duyệt).
/// </summary>
public class MapConfigDto
{
    public bool HasMapTiler { get; set; }
    public string DefaultStyle { get; set; } = "esri-dark";
    public string TileProxyPrefix { get; set; } = "/api/v1/map/tiles";
}

/// <summary>
/// Tóm tắt tỷ lệ chuyển đổi cơ cấu ngành và dịch chuyển vốn/lao động của một quốc gia.
/// </summary>
public class ConversionSummaryDto
{
    public double OverallConversionRatePct { get; set; }
    public double CapitalShiftedUsdBn { get; set; }
    public double LaborShiftedPct { get; set; }
    public string DominantShiftHeadlineVi { get; set; } = string.Empty;
}

/// <summary>
/// Ngành đã lên đỉnh chu kỳ / bão hòa tại quốc gia (🔵 ĐÃ LÊN).
/// </summary>
public class MaturedIndustryItemDto
{
    public string Name { get; set; } = string.Empty;
    public string SectorCode { get; set; } = string.Empty;
    public double SharePct { get; set; }
    public double GrowthPct { get; set; }
    public double OutflowConversionPct { get; set; }
    public string ReplacedBy { get; set; } = string.Empty;
    public string ReasonVi { get; set; } = string.Empty;
}

/// <summary>
/// Ngành đang lên mạnh trong giai đoạn hiện tại (🟢 ĐANG LÊN MẠNH).
/// </summary>
public class RisingIndustryItemDto
{
    public string Name { get; set; } = string.Empty;
    public string SectorCode { get; set; } = string.Empty;
    public double SharePct { get; set; }
    public double GrowthPct { get; set; }
    public double InflowConversionPct { get; set; }
    public double GrossMarginPct { get; set; }
    public string ReasonVi { get; set; } = string.Empty;
    public string EvidenceUrl { get; set; } = string.Empty;
}

/// <summary>
/// Ngành đột phá tiềm năng sóng 2027–2036 (🚀 CÓ THỂ LÊN).
/// </summary>
public class EmergingIndustryItemDto
{
    public string Name { get; set; } = string.Empty;
    public string SectorCode { get; set; } = string.Empty;
    public double BreakoutProbabilityPct { get; set; }
    public double ProjectedCagrPct { get; set; }
    public string CapitalTier { get; set; } = string.Empty;
    public string ReplacesWhat { get; set; } = string.Empty;
    public string ActionableOpportunityVi { get; set; } = string.Empty;
    public string InvestmentVerdict { get; set; } = string.Empty;
    public string EvidenceUrl { get; set; } = string.Empty;
}

/// <summary>
/// Ngành đang thu hẹp hoặc bị thay thế tại quốc gia (🔴 ĐANG THU HẸP).
/// </summary>
public class DecliningIndustryItemDto
{
    public string Name { get; set; } = string.Empty;
    public string SectorCode { get; set; } = string.Empty;
    public double SharePct { get; set; }
    public double DeclineRatePct { get; set; }
    public string AbsorbedBy { get; set; } = string.Empty;
    public double AbsorptionRatePct { get; set; }
    public string ReasonVi { get; set; } = string.Empty;
}

/// <summary>
/// Liên kết luồng chuyển đổi giữa các giai đoạn chu kỳ để dựng biểu đồ Sankey tương tác.
/// </summary>
public class SankeyConversionLinkDto
{
    public string FromStage { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string ToStage { get; set; } = string.Empty;
    public string ToName { get; set; } = string.Empty;
    public double ConversionRatePct { get; set; }
    public double VolumeUsdBn { get; set; }
    public string ColorHex { get; set; } = "#38bdf8";
    public string DriverVi { get; set; } = string.Empty;
}

/// <summary>
/// Hồ sơ đầy đủ 4 giai đoạn chu kỳ ngành &amp; tỷ lệ chuyển đổi cho từng quốc gia/địa bàn.
/// </summary>
public class CountryLifecycleResponseDto
{
    public string GeoCode { get; set; } = string.Empty;
    public string GeoName { get; set; } = string.Empty;
    public int Year { get; set; }
    public string TopRisingSector { get; set; } = string.Empty;
    public double TopRisingGrowthPct { get; set; }
    public double ConversionRatePct { get; set; }
    public string EmergingHeadline { get; set; } = string.Empty;
    public ConversionSummaryDto ConversionSummary { get; set; } = new();
    public List<MaturedIndustryItemDto> Matured { get; set; } = new();
    public List<RisingIndustryItemDto> Rising { get; set; } = new();
    public List<EmergingIndustryItemDto> Emerging { get; set; } = new();
    public List<DecliningIndustryItemDto> Declining { get; set; } = new();
    public List<SankeyConversionLinkDto> SankeyLinks { get; set; } = new();
}

/// <summary>
/// Tóm tắt nhẹ chu kỳ ngành của từng quốc gia dùng cho nhãn bản đồ và Ma trận 46 quốc gia.
/// </summary>
public class CountryLifecycleSummaryDto
{
    public string GeoCode { get; set; } = string.Empty;
    public string GeoName { get; set; } = string.Empty;
    public int Level { get; set; }
    public double ConversionRatePct { get; set; }
    public double CapitalShiftedUsdBn { get; set; }
    public double LaborShiftedPct { get; set; }
    public string TopMaturedSector { get; set; } = string.Empty;
    public string TopRisingSector { get; set; } = string.Empty;
    public string TopRisingShort { get; set; } = string.Empty;
    public double TopRisingGrowthPct { get; set; }
    public string TopEmergingSector { get; set; } = string.Empty;
    public double TopEmergingProbPct { get; set; }
    public string EmergingHeadline { get; set; } = string.Empty;
    public string DominantShiftHeadlineVi { get; set; } = string.Empty;
}

/// <summary>
/// Thống kê tổng hợp kho dữ liệu hành chính đa tầng (Việt Nam 10.051 xã/phường + 45 quốc gia trọng điểm).
/// </summary>
public class AdminAtlasSummaryDto
{
    public int CountriesCount { get; set; }
    public int VietnamProvinces { get; set; }
    public int VietnamDistricts { get; set; }
    public int VietnamWards { get; set; }
    public int GlobalProvinces { get; set; }
    public int GlobalDistricts { get; set; }
    public int GlobalWards { get; set; }
    public int TotalBundledUnits { get; set; }
    public bool SupportsGlobalLiveOsm { get; set; } = true;
}

/// <summary>
/// Đơn vị hành chính chuẩn hóa (Quốc gia / Tỉnh-Bang / Quận-Huyện / Xã-Phường-KCN).
/// </summary>
public class AdminUnitDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
    public int Level { get; set; }
    public string? ParentCode { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string AdminPath { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
    public string? TagOrZone { get; set; }
    public string? DominantSector { get; set; }
    public double? EstimatedCapitalUsdBn { get; set; }
    public bool IsLiveOsm { get; set; }
    public int ChildCount { get; set; }
}

/// <summary>
/// Kết quả tìm kiếm địa bàn hành chính hỗ trợ tiếng Việt không dấu và OSM toàn cầu.
/// </summary>
public class AdminSearchHitDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string AdminPath { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public int Level { get; set; }
    public double Lat { get; set; }
    public double Lng { get; set; }
    public string? ZoneTag { get; set; }
    public string? DominantSector { get; set; }
    public double? EstimatedCapitalUsdBn { get; set; }
    public bool IsLiveOsm { get; set; }
    public double Score { get; set; }
}

/// <summary>
/// Chi tiết dịch chuyển mô hình tổ chức doanh nghiệp theo một khía cạnh vận hành.
/// </summary>
public class OrgShiftBreakdownItemDto
{
    public string Dimension { get; set; } = string.Empty;
    public string FromModel { get; set; } = string.Empty;
    public string ToModel { get; set; } = string.Empty;
    public double ShiftPct { get; set; }
}

/// <summary>
/// Hồ sơ vốn, luồng tiền, dòng chảy vào/ra và tái cấu trúc tổ chức tại một Tỉnh/Huyện/Xã/Phường cụ thể.
/// </summary>
public class AdminLocationCapitalProfileDto
{
    public AdminUnitDto Unit { get; set; } = new();
    public int Year { get; set; }
    public double EstimatedLocalCapitalUsdBn { get; set; }
    public List<string> PrimaryMoneyChannels { get; set; } = new();
    public string OrgRestructuringSummary { get; set; } = string.Empty;
    public List<OrgShiftBreakdownItemDto> OrgBreakdown { get; set; } = new();
    public List<EnrichedFlowEdgeDto> InboundFlows { get; set; } = new();
    public List<EnrichedFlowEdgeDto> OutboundFlows { get; set; } = new();
}

/// <summary>
/// Dự báo chuyển dịch cơ cấu từng năm giai đoạn 2026–2036 cho bất kỳ Quốc gia, Tỉnh/Bang hoặc Xã/Phường nào.
/// </summary>
public class YearlyStructuralShiftResponseDto
{
    public string GeoCode { get; set; } = string.Empty;
    public string GeoName { get; set; } = string.Empty;
    public string AdminPath { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public int Level { get; set; }
    public string Scenario { get; set; } = "baseline";
    public string ScenarioDescription { get; set; } = string.Empty;
    public int FromYear { get; set; }
    public int ToYear { get; set; }
    public string DominantSector { get; set; } = string.Empty;
    public string LocalClusterTag { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
    public List<YearlyShiftItemDto> Years { get; set; } = new();
}

/// <summary>
/// Bức tranh kinh tế, cơ cấu 8 ngành, luồng tiền, tái cấu trúc tổ chức và top xã/phường hút vốn của một năm riêng lẻ.
/// </summary>
public class YearlyShiftItemDto
{
    public int Year { get; set; }
    public double TotalGdpOrScaleUsdBn { get; set; }
    public double CapitalInflowUsdBn { get; set; }
    public double MoneyFlowVelocityScore { get; set; }
    public string MoneyFlowSummary { get; set; } = string.Empty;
    public string TopRisingSectorCode { get; set; } = string.Empty;
    public string TopRisingSectorName { get; set; } = string.Empty;
    public double TopRisingDeltaPct { get; set; }
    public double TopRisingGrowthPct { get; set; }
    public string TopDecliningSectorCode { get; set; } = string.Empty;
    public string TopDecliningSectorName { get; set; } = string.Empty;
    public double TopDecliningDeltaPct { get; set; }
    public List<YearlySectorShareDto> SectorShares { get; set; } = new();
    public string OrgRestructuringFrom { get; set; } = string.Empty;
    public string OrgRestructuringTo { get; set; } = string.Empty;
    public double WorkforceShiftPct { get; set; }
    public double AiAutomationPct { get; set; }
    public List<NamedWardCapitalTargetDto> NamedWardDestinations { get; set; } = new();
    public string YearCatalyst { get; set; } = string.Empty;
    public string YearRisk { get; set; } = string.Empty;
}

/// <summary>
/// Tỷ trọng và tốc độ tăng trưởng của một nhóm ngành tại một năm cụ thể (tổng 8 ngành luôn bằng 100.0%).
/// </summary>
public class YearlySectorShareDto
{
    public string SectorCode { get; set; } = string.Empty;
    public string SectorName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#38bdf8";
    public double SharePct { get; set; }
    public double DeltaVsPrevYearPct { get; set; }

    /// <summary>Tốc độ tăng trưởng so với năm trước (YoY %).</summary>
    [System.Text.Json.Serialization.JsonPropertyName("yoyGrowthPct")]
    public double YoYGrowthPct { get; set; }

    public double GdpBillionUsd { get; set; }
}

/// <summary>
/// Điểm đến hành chính cụ thể (Tỉnh/Bang › Quận/Huyện › Xã/Phường/KCN) nhận dòng vốn lớn nhất trong năm.
/// </summary>
public class NamedWardCapitalTargetDto
{
    public string AdminCode { get; set; } = string.Empty;
    public string AdminPath { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public string DistrictName { get; set; } = string.Empty;
    public string WardName { get; set; } = string.Empty;
    public double CapitalUsdBn { get; set; }
    public string FocusSector { get; set; } = string.Empty;
    public string AnchorDriver { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
}

/// <summary>
/// Phân rã định lượng các nhân tố quyết định mức tăng/giảm (%) của một tuyến dòng chảy trong giai đoạn 2027–2036.
/// </summary>
public class FlowProjectionBreakdownDto
{
    public string SourceCountryCode { get; set; } = string.Empty;
    public string TargetCountryCode { get; set; } = string.Empty;
    public string SourceLeaderName { get; set; } = string.Empty;
    public string TargetLeaderName { get; set; } = string.Empty;
    public string RelationshipStatus { get; set; } = "NEUTRAL_TRADE";
    public string RelationshipLabelVi { get; set; } = "Thương mại chuẩn";

    /// <summary>Tác động cộng hưởng/ma sát lãnh đạo &amp; hàng rào thuế quan (%).</summary>
    public double LeaderAndTariffPct { get; set; }

    /// <summary>Điểm thưởng tái định tuyến chuỗi cung ứng China+1 / Friend-shoring (%).</summary>
    public double ReroutingBonusPct { get; set; }

    /// <summary>Mức bù đắp điểm yếu cấu trúc 2027–2036 của nền kinh tế đích (%).</summary>
    public double CatchUpRealizationPct { get; set; }

    /// <summary>Tác động từ biến động Chỉ số Niềm tin Tương lai 2026 ➔ 2036 (%).</summary>
    public double FutureConfidencePct { get; set; }

    /// <summary>Sóng cấu trúc công nghệ / chuyển dịch xanh / suy giảm hóa thạch (%).</summary>
    public double SectorWavePct { get; set; }

    /// <summary>Tổng biến động ròng (%) so với mốc 2026 tại năm đang xem.</summary>
    public double TotalChangePct { get; set; }

    /// <summary>Tóm tắt công thức nhân tố dễ hiểu bằng tiếng Việt.</summary>
    public string FormulaSummaryVi { get; set; } = string.Empty;
}

/// <summary>
/// Đối thủ chiến lược và ma sát cạnh tranh của một nền kinh tế lớn.
/// </summary>
public class StrategicRivalItemDto
{
    public string RivalGeoCode { get; set; } = string.Empty;
    public string RivalNameVi { get; set; } = string.Empty;
    public string FrictionType { get; set; } = string.Empty;
    public int IntensityScore { get; set; }
    public string RivalStrategyVi { get; set; } = string.Empty;
    public string ImpactSummaryVi { get; set; } = string.Empty;
}

/// <summary>
/// Điểm nghẽn thực tế năm 2026 của một quốc gia.
/// </summary>
public class CountryWeaknessItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Severity { get; set; } = "Cao";
    public string DetailVi { get; set; } = string.Empty;
}

/// <summary>
/// Đòn bẩy bù đắp điểm yếu trong 5–10 năm tới (2027–2036).
/// </summary>
public class CatchUpDriverItemDto
{
    public string Title { get; set; } = string.Empty;
    public string RealizationHorizon { get; set; } = "2027–2033";
    public int OffsetPowerScore { get; set; }
    public string OffsetsWeakness { get; set; } = string.Empty;
    public string DetailVi { get; set; } = string.Empty;
}

/// <summary>
/// Hồ sơ Địa chính trị, Nguyên thủ, Đối thủ, Điểm yếu 2026 → Bù đắp 2036 và Niềm tin Tương lai của 1 trong 14 nền kinh tế lớn.
/// </summary>
public class CountryGeopoliticalProfileDto
{
    public string GeoCode { get; set; } = string.Empty;
    public string CountryNameVi { get; set; } = string.Empty;
    public string FlagEmoji { get; set; } = string.Empty;
    public string RegionTag { get; set; } = string.Empty;
    public string LeaderName { get; set; } = string.Empty;
    public string LeaderRole { get; set; } = string.Empty;
    public string TermContext { get; set; } = string.Empty;
    public string PersonalityAndDoctrine { get; set; } = string.Empty;
    public string LeadershipStyleTag { get; set; } = string.Empty;
    public List<StrategicRivalItemDto> RivalsAndStrategicFriction { get; set; } = new();
    public List<CountryWeaknessItemDto> Current2026Weaknesses { get; set; } = new();
    public List<CatchUpDriverItemDto> CatchUpDrivers2027To2036 { get; set; } = new();
    public int FutureConfidenceIndex2026 { get; set; }
    public int FutureConfidenceIndexAtYear { get; set; }
    public int FutureConfidenceIndex2036 { get; set; }
    public int ConfidenceDelta2026To2036 { get; set; }
    public string ConfidenceRationaleVi { get; set; } = string.Empty;
    public double CatchUpRealizationPctAtYear { get; set; }
    public double NetStructuralMomentumPct { get; set; }
    public string MacroOutlookSummaryVi { get; set; } = string.Empty;
}

/// <summary>
/// Mối quan hệ ma sát / đồng minh song phương giữa hai nền kinh tế.
/// </summary>
public class BilateralFrictionDto
{
    public string CountryA { get; set; } = string.Empty;
    public string CountryB { get; set; } = string.Empty;
    public string CountryANameVi { get; set; } = string.Empty;
    public string CountryBNameVi { get; set; } = string.Empty;
    public string RelationshipStatus { get; set; } = "NEUTRAL_TRADE";
    public string RelationshipLabelVi { get; set; } = string.Empty;
    public double LeaderFrictionImpactPct { get; set; }
    public double TariffDragPct { get; set; }
    public double ChinaPlusOneReroutingBonusPct { get; set; }
    public string StrategicThesisVi { get; set; } = string.Empty;
    public List<string> KeyFlashpoints { get; set; } = new();
}

/// <summary>
/// Phản hồi tổng quan Địa chính trị &amp; Lãnh đạo cho GET /api/v1/forecast/geopolitics?year=2036.
/// </summary>
public class GeopoliticalOverviewResponseDto
{
    public int Year { get; set; }
    public string GlobalMacroRegimeTitleVi { get; set; } = string.Empty;
    public string GlobalMacroRegimeThesisVi { get; set; } = string.Empty;
    public string Post2029CycleNoteVi { get; set; } = string.Empty;
    public string ModelFormulaVi { get; set; } = string.Empty;
    public List<CountryGeopoliticalProfileDto> Countries { get; set; } = new();
    public List<BilateralFrictionDto> TopRivalMatchups { get; set; } = new();
}

/// <summary>
/// Phản hồi so sánh đối đầu trực diện 2 nền kinh tế cho GET /api/v1/forecast/geopolitics/compare?a=US&amp;b=CN&amp;year=2036.
/// </summary>
public class GeopoliticalComparisonDto
{
    public int Year { get; set; }
    public CountryGeopoliticalProfileDto CountryA { get; set; } = new();
    public CountryGeopoliticalProfileDto CountryB { get; set; } = new();
    public BilateralFrictionDto BilateralRelation { get; set; } = new();
    public string LeaderClashAnalysisVi { get; set; } = string.Empty;
    public int ConfidenceGap2026 { get; set; }
    public int ConfidenceGapAtYear { get; set; }
    public int ConfidenceGap2036 { get; set; }
    public string WinnerBy2036VerdictVi { get; set; } = string.Empty;
    public List<string> SupplyChainShiftCorridorsVi { get; set; } = new();
    public string VietnamSpilloverVi { get; set; } = string.Empty;
}
