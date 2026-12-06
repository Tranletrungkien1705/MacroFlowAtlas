using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ quét tri thức kinh tế mở từ World Bank Open Data API v2 hoặc nguồn JSON tùy chỉnh.
/// </summary>
public interface IWorldKnowledgeScannerService
{
    /// <summary>
    /// Thực hiện quét dữ liệu thực tế từ World Bank Open Data API v2 (có cơ chế fallback an toàn khi offline),
    /// đồng bộ chỉ số vào DB và ghi nhận nhật ký ScanJobLog.
    /// </summary>
    /// <param name="request">Tham số quốc gia cần quét và tùy chọn tính lại dự báo.</param>
    /// <param name="ct">Token hủy bất đồng bộ.</param>
    /// <returns>Nhật ký phiên quét vừa thực hiện.</returns>
    Task<ScanJobLog> SyncWorldBankAsync(
        ScannerSyncRequest request,
        CancellationToken ct = default);

    /// <summary>
    /// Nạp trực tiếp danh sách chỉ số tri thức từ payload JSON bên ngoài vào cơ sở dữ liệu.
    /// </summary>
    /// <param name="request">Payload chỉ số tùy chỉnh.</param>
    /// <param name="ct">Token hủy bất đồng bộ.</param>
    /// <returns>Nhật ký phiên nạp tri thức.</returns>
    Task<ScanJobLog> IngestCustomKnowledgeAsync(
        CustomKnowledgeIngestRequest request,
        CancellationToken ct = default);

    /// <summary>
    /// Lấy danh sách lịch sử các phiên quét tri thức gần nhất.
    /// </summary>
    /// <param name="take">Số bản ghi tối đa.</param>
    /// <param name="ct">Token hủy bất đồng bộ.</param>
    /// <returns>Danh sách nhật ký quét.</returns>
    Task<List<ScanJobLog>> GetLogsAsync(int take = 25, CancellationToken ct = default);

    /// <summary>
    /// Lấy trạng thái hiện tại của dịch vụ quét tự động World Bank Open Data API.
    /// </summary>
    /// <param name="ct">Token hủy bất đồng bộ.</param>
    /// <returns>Thông tin trạng thái quét tự động và phiên quét gần nhất.</returns>
    Task<ScannerStatusDto> GetStatusAsync(CancellationToken ct = default);
}
