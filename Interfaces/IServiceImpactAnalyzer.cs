using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ phân tích chuyên sâu mức độ dẫn dắt của 7 ngành phi dịch vụ lên Ngành Dịch vụ.
/// </summary>
public interface IServiceImpactAnalyzer
{
    /// <summary>
    /// Phân tích toàn bộ 7 ngành (Kinh tế, Y tế, Khoa học, Xây dựng, Công nghiệp, Nông nghiệp, Năng lượng)
    /// để lượng hóa sức khỏe, tăng trưởng YoY, động lực chính, rủi ro và bài phân tích Ngành Dịch vụ.
    /// </summary>
    /// <param name="geoCode">Mã địa bàn cần phân tích.</param>
    /// <param name="year">Năm lịch sử hoặc dự báo.</param>
    /// <param name="ct">Token hủy bất đồng bộ.</param>
    /// <returns>Báo cáo phân tích Ngành Dịch vụ toàn diện.</returns>
    Task<ServiceImpactAnalysisDto> AnalyzeAsync(
        string geoCode,
        int year,
        CancellationToken ct = default);
}
