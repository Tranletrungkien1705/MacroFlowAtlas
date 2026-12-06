using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng bộ máy cố vấn đầu tư và mô hình hóa hiệu ứng lấn át chính sách giữa các phân ngành cụ thể.
/// </summary>
public interface IInvestmentAdvisorService
{
    /// <summary>
    /// Phân tích danh mục 28+ phân ngành cụ thể tại địa bàn, năm và kịch bản để xếp hạng
    /// NÊN ĐẦU TƯ, THEO DÕI và TRÁNH / LẤN ÁT cùng lộ trình hành động 1-3 năm và 3-10 năm.
    /// </summary>
    Task<InvestmentAdvisorResponseDto> EvaluateInvestmentAsync(
        string geoCode,
        int year,
        string scenario = "baseline",
        CancellationToken ct = default);
}
