using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.AspNetCore.Authorization;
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

    /// <summary>Tạo mới sản phẩm / hàng hóa kinh tế (Master CRUD).</summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] UpsertEconomicProductRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var created = await _productService.CreateProductAsync(request, ct);
            return CreatedAtAction(nameof(GetByCode), new { code = created.Code }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>Cập nhật sản phẩm / hàng hóa theo mã Code (Master CRUD).</summary>
    [Authorize]
    [HttpPut("{code}")]
    public async Task<IActionResult> UpdateProduct(string code, [FromBody] UpsertEconomicProductRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var updated = await _productService.UpdateProductAsync(code, request, ct);
            if (updated == null) return NotFound(new { message = $"Không tìm thấy sản phẩm '{code}'." });
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Xóa sản phẩm / hàng hóa theo mã Code (Master CRUD).</summary>
    [Authorize]
    [HttpDelete("{code}")]
    public async Task<IActionResult> DeleteProduct(string code, CancellationToken ct = default)
    {
        var deleted = await _productService.DeleteProductAsync(code, ct);
        if (!deleted) return NotFound(new { message = $"Không tìm thấy sản phẩm '{code}'." });
        return NoContent();
    }
}
