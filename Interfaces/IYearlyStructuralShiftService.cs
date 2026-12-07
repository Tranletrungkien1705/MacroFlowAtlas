using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Dịch vụ mô phỏng và dự báo chuyển dịch cơ cấu ngành từng năm (2026–2036)
/// cho Toàn cầu, từng quốc gia, tỉnh/bang, quận/huyện và từng xã/phường/KCN.
/// </summary>
public interface IYearlyStructuralShiftService
{
    /// <summary>
    /// Tính toán chuỗi chuyển dịch cơ cấu 8 ngành, luồng tiền, tái cấu trúc tổ chức
    /// và top điểm đến xã/phường hút vốn theo từng năm riêng lẻ.
    /// </summary>
    Task<YearlyStructuralShiftResponseDto?> ComputeYearlyShiftAsync(
        string geoCode,
        int fromYear = 2026,
        int toYear = 2036,
        string scenario = "baseline",
        CancellationToken ct = default);
}
