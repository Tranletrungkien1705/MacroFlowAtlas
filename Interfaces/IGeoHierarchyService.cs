using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ truy vấn cây địa lý đa cấp và phân loại ngành 2 tầng (Nhóm ngành -> Ngành cụ thể).
/// </summary>
public interface IGeoHierarchyService
{
    /// <summary>Lấy danh sách nút địa lý lọc theo cấp độ, mã cha hoặc khung tọa độ nhìn thấy.</summary>
    Task<List<GeoNode>> GetNodesAsync(
        int? level,
        string? parentCode,
        double? minLat,
        double? maxLat,
        double? minLng,
        double? maxLng,
        CancellationToken ct = default);

    /// <summary>Lấy đường dẫn phân cấp đầy đủ (breadcrumb) từ gốc Thế giới đến địa bàn chỉ định.</summary>
    Task<List<GeoNode>> GetBreadcrumbAsync(string geoCode, CancellationToken ct = default);

    /// <summary>Lấy toàn bộ danh mục 8 nhóm ngành cấp 1.</summary>
    Task<List<Sector>> GetSectorsAsync(CancellationToken ct = default);

    /// <summary>Lấy danh mục phân ngành cụ thể cấp 2, có thể lọc theo mã nhóm ngành.</summary>
    Task<List<SubIndustry>> GetSubIndustriesAsync(string? sectorCode = null, CancellationToken ct = default);
}
