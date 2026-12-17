using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API Kho Tri thức Kinh tế Toàn văn (Knowledge Dossiers), Nạp gói KnowledgeBase/*.json
/// và Phân tích Đọc hiểu Toàn văn Báo cáo Kinh tế Mới.
/// </summary>
[ApiController]
[Route("api/v1/knowledge")]
public class KnowledgeController : ControllerBase
{
    private readonly IKnowledgeComprehensionService _comprehension;

    /// <summary>Khởi tạo KnowledgeController.</summary>
    public KnowledgeController(IKnowledgeComprehensionService comprehension)
    {
        _comprehension = comprehension;
    }

    /// <summary>Lấy danh sách hồ sơ tri thức toàn văn lọc theo trụ cột, địa bàn, thời kỳ và tìm kiếm ngữ nghĩa.</summary>
    [HttpGet("dossiers")]
    public async Task<IActionResult> GetDossiers(
        [FromQuery] string? pillar = null,
        [FromQuery] string? geoCode = null,
        [FromQuery] string? era = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var result = await _comprehension.GetDossiersAsync(pillar, geoCode, era, q, ct);
        return Ok(result);
    }

    /// <summary>Lấy danh sách tín hiệu ngành mới nổi được tổng hợp từ kho tri thức toàn văn.</summary>
    [HttpGet("emerging")]
    public async Task<IActionResult> GetEmerging(
        [FromQuery] string? geoCode = null,
        CancellationToken ct = default)
    {
        var result = await _comprehension.GetEmergingIndustriesAsync(geoCode, ct);
        return Ok(result);
    }

    /// <summary>Quét và nạp lại toàn bộ các tệp *.json trong thư mục KnowledgeBase/ vào DB.</summary>
    [Authorize]
    [HttpPost("reload-packs")]
    public async Task<IActionResult> ReloadPacks(CancellationToken ct = default)
    {
        var log = await _comprehension.ReloadKnowledgePacksAsync(ct);
        return Ok(log);
    }

    /// <summary>Đọc hiểu toàn văn một báo cáo/bài viết kinh tế mới và tổng hợp cơ hội mới vào DB.</summary>
    [Authorize]
    [HttpPost("analyze-text")]
    public async Task<IActionResult> AnalyzeFullText(
        [FromBody] FullTextComprehensionRequest request,
        CancellationToken ct = default)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Content))
        {
            return BadRequest(new { message = "Toàn văn nội dung báo cáo không được rỗng." });
        }

        try
        {
            var result = await _comprehension.AnalyzeAndStoreFullTextAsync(request, ct);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
