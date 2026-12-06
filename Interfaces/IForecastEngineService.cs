using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng bộ máy dự báo 10 năm tương lai (2027-2036) dựa trên Holt-Winters giảm chấn và ma trận co giãn liên ngành.
/// </summary>
public interface IForecastEngineService
{
    /// <summary>
    /// Lấy chuỗi dữ liệu lịch sử (cận hiện đại/hiện đại) nối tiếp dự báo 10 năm (2027-2036) với dải P10/P50/P90.
    /// </summary>
    /// <param name="geoCode">Mã địa bàn.</param>
    /// <param name="sectorCode">Mã ngành.</param>
    /// <param name="scenario">Kịch bản: baseline, optimistic, stress.</param>
    /// <param name="ct">Token hủy bất đồng bộ.</param>
    /// <returns>Chuỗi thời gian dự báo đầy đủ.</returns>
    Task<ForecastSeriesResponseDto> GetForecastSeriesAsync(
        string geoCode,
        string sectorCode,
        string scenario = "baseline",
        CancellationToken ct = default);

    /// <summary>
    /// Tính toán lại và lưu trữ bền vững dự báo 2027-2036 xuống cơ sở dữ liệu theo kịch bản chỉ định.
    /// </summary>
    /// <param name="geoCode">Mã địa bàn cụ thể hoặc null để tính cho các nút trọng điểm.</param>
    /// <param name="scenario">Kịch bản dự báo.</param>
    /// <param name="ct">Token hủy bất đồng bộ.</param>
    /// <returns>Số lượng bản ghi dự báo đã cập nhật/tạo mới.</returns>
    Task<int> RecomputeAndPersistAsync(
        string? geoCode,
        string scenario = "baseline",
        CancellationToken ct = default);
}
