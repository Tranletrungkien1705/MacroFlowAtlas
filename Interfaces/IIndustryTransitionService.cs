using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ truy vấn quy luật chuyển đổi và thay thế ngành theo đa khu vực và khoảng thời gian.
/// </summary>
public interface IIndustryTransitionService
{
    /// <summary>
    /// Lọc danh sách các chuyển đổi ngành (ngành cũ suy giảm -> ngành mới thay thế) theo danh sách quốc gia/khu vực
    /// và khoảng thời gian từ năm - đến năm, đảm bảo kèm liên kết bằng chứng thực chứng.
    /// </summary>
    Task<List<IndustryTransition>> GetTransitionsAsync(
        IEnumerable<string>? geoCodes,
        int? fromYear,
        int? toYear,
        CancellationToken ct = default);
}
