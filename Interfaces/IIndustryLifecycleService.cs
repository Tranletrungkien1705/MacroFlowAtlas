using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Dịch vụ tính toán chu kỳ ngành 4 giai đoạn (Đã lên / Đang lên / Có thể lên / Thu hẹp),
/// tỷ lệ chuyển đổi cơ cấu (%) và dữ liệu luồng Sankey cho Toàn cầu và từng quốc gia.
/// </summary>
public interface IIndustryLifecycleService
{
    /// <summary>Lấy hồ sơ chu kỳ ngành 4 giai đoạn và liên kết Sankey cho một địa bàn và năm.</summary>
    Task<CountryLifecycleResponseDto?> GetCountryLifecycleAsync(string geoCode, int year = 2026, CancellationToken ct = default);

    /// <summary>Lấy bảng tóm tắt chu kỳ cho Toàn cầu và toàn bộ 46+ quốc gia phục vụ nhãn bản đồ và Ma trận so sánh.</summary>
    Task<List<CountryLifecycleSummaryDto>> GetAllCountrySummariesAsync(int year = 2026, CancellationToken ct = default);
}
