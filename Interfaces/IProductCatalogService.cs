using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Interfaces;

/// <summary>
/// Hợp đồng dịch vụ truy vấn danh mục sản phẩm kinh tế và gắn kết sản phẩm vào luồng dòng chảy / địa bàn.
/// </summary>
public interface IProductCatalogService
{
    /// <summary>Truy vấn danh mục sản phẩm kèm KPI tổng hợp theo ngành, địa bàn, thời kỳ, từ khóa và khuyến nghị.</summary>
    Task<ProductCatalogResponseDto> QueryProductsAsync(
        string? sectorCode = null,
        string? regionCode = null,
        string? era = null,
        string? q = null,
        string? verdict = null,
        CancellationToken ct = default);

    /// <summary>Lấy chi tiết một sản phẩm theo mã Code.</summary>
    Task<EconomicProduct?> GetByCodeAsync(string code, CancellationToken ct = default);

    /// <summary>Lấy danh sách sản phẩm tiêu biểu tại một địa bàn (tự động kế thừa từ cấp cha và toàn cầu).</summary>
    Task<List<EconomicProduct>> GetTopProductsForRegionAsync(
        string geoCode,
        int limit = 10,
        CancellationToken ct = default);

    /// <summary>Làm giàu danh sách cạnh dòng chảy với tối đa 3 sản phẩm tiêu biểu cho mỗi tuyến.</summary>
    Task<List<EnrichedFlowEdgeDto>> EnrichFlowEdgesAsync(
        IReadOnlyList<SectorFlowEdge> edges,
        CancellationToken ct = default);

    /// <summary>Tạo mới một sản phẩm kinh tế (Master CRUD).</summary>
    Task<EconomicProduct> CreateProductAsync(UpsertEconomicProductRequest request, CancellationToken ct = default);

    /// <summary>Cập nhật thông tin sản phẩm theo mã Code (Master CRUD).</summary>
    Task<EconomicProduct?> UpdateProductAsync(string code, UpsertEconomicProductRequest request, CancellationToken ct = default);

    /// <summary>Xóa sản phẩm theo mã Code (Master CRUD).</summary>
    Task<bool> DeleteProductAsync(string code, CancellationToken ct = default);
}
