using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng bộ máy Đọc hiểu Toàn văn Tri thức Kinh tế và Nạp Gói Tri thức (Knowledge Pack Engine).
/// Không phụ thuộc danh sách từ khóa cứng: đọc hiểu ngữ nghĩa toàn văn hồ sơ, động lực cầu, dòng vốn và cơ hội mới.
/// </summary>
public interface IKnowledgeComprehensionService
{
    /// <summary>
    /// Truy vấn và đọc hiểu toàn bộ hồ sơ tri thức kinh tế lọc theo trụ cột, địa bàn, thời kỳ và truy vấn tìm kiếm toàn văn.
    /// </summary>
    Task<DossierListResponseDto> GetDossiersAsync(
        string? pillar = null,
        string? geoCode = null,
        string? era = null,
        string? query = null,
        CancellationToken ct = default);

    /// <summary>Lấy danh sách các tín hiệu ngành mới nổi.</summary>
    Task<List<EmergingIndustrySignal>> GetEmergingIndustriesAsync(
        string? geoCode = null,
        CancellationToken ct = default);

    /// <summary>
    /// Đọc và nạp lại toàn bộ các tệp *.json trong thư mục KnowledgeBase/ một cách an toàn (idempotent).
    /// </summary>
    Task<ScanJobLog> ReloadKnowledgePacksAsync(CancellationToken ct = default);

    /// <summary>
    /// Tiếp nhận toàn văn một báo cáo/bài viết kinh tế, phân tích cấu trúc đa chiều
    /// (động lực cầu, cơ chế dòng vốn, chính sách, xu hướng thế giới, cơ hội mới) và lưu hồ sơ vào DB.
    /// </summary>
    Task<FullTextComprehensionResultDto> AnalyzeAndStoreFullTextAsync(
        FullTextComprehensionRequest request,
        CancellationToken ct = default);
}
