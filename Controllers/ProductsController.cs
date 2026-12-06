using MacroFlowAtlas.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API truy vấn danh mục sản phẩm, hàng hóa, dịch vụ chiến lược và cơ hội đầu tư chuỗi giá trị.
/// </summary>
[ApiController]
[Route("api/v1/products")]
public class ProductsController : ControllerBase
{
    private readonly IProductCatalogService _productService;

    /// <summary>Khởi tạo ProductsController.</summary>
    public ProductsController(IProductCatalogService productService)
    {
        _productService = productService;
    }

    /// <summary>
    /// Truy vấn danh mục 64+ sản phẩm kinh tế theo nhóm ngành, địa bàn, thời kỳ, từ khóa và khuyến nghị đầu tư.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? sectorCode = null,
        [FromQuery] string? regionCode = null,
        [FromQuery] string? era = null,
        [FromQuery] string? q = null,
        [FromQuery] string? verdict = null,
        CancellationToken ct = default)
    {
        var result = await _productService.QueryProductsAsync(sectorCode, regionCode, era, q, verdict, ct);
        return Ok(result);
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một sản phẩm cụ thể theo mã định danh Code.
    /// </summary>
    [HttpGet("{code}")]
    public async Task<IActionResult> GetByCode(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 48)
        {
            return BadRequest(new { message = "Mã sản phẩm không hợp lệ." });
        }

        var item = await _productService.GetByCodeAsync(code, ct);
        if (item == null)
        {
            return NotFound(new { message = $"Không tìm thấy sản phẩm '{code}'." });
        }

        return Ok(item);
    }
}
