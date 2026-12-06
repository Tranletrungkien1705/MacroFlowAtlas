using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ quản lý và truy vấn các luồng biến động vĩ mô, chỉ số ngành và sự kiện lịch sử.
/// </summary>
public interface IMacroFlowService
{
    /// <summary>Truy vấn các cạnh dòng chảy lưu trên DB theo năm, nhóm ngành, phân ngành và cấp địa lý.</summary>
    Task<List<SectorFlowEdge>> GetFlowsAsync(
        int year,
        string? sectorCode,
        int? level = null,
        string? parentCode = null,
        string? subIndustryCode = null,
        CancellationToken ct = default);

    /// <summary>Lưu hàng loạt hoặc cập nhật các cạnh dòng chảy vào cơ sở dữ liệu server.</summary>
    Task<List<SectorFlowEdge>> UpsertFlowBatchAsync(
        IEnumerable<FlowEdgeUpsertRequest> requests,
        CancellationToken ct = default);

    /// <summary>Lấy chỉ số ngành theo năm và địa bàn.</summary>
    Task<List<SectorAnnualMetric>> GetMetricsByGeoAndYearAsync(
        string geoCode,
        int year,
        CancellationToken ct = default);

    /// <summary>Lấy các sự kiện lịch sử và cột mốc dự báo.</summary>
    Task<List<HistoricalMacroEvent>> GetEventsAsync(
        int? year = null,
        string? era = null,
        string? geoCode = null,
        CancellationToken ct = default);

    /// <summary>Lấy danh sách các mốc năm có sẵn trên trục thời gian từ Cổ đại đến 2036.</summary>
    Task<List<int>> GetTimelineYearsAsync(CancellationToken ct = default);
}
