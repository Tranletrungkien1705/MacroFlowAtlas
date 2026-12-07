using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API tra cứu địa bàn hành chính 4 tầng (10.051 xã/phường Việt Nam + 45 quốc gia + OSM live)
/// và dự báo chuyển dịch cơ cấu từng năm (2026–2036).
/// </summary>
[ApiController]
[Route("api/v1/admin")]
public class AdminAtlasController : ControllerBase
{
    private readonly AdminAtlasService _atlas;
    private readonly IYearlyStructuralShiftService _shiftService;
    private readonly IMacroFlowService _flowService;
    private readonly IProductCatalogService _productService;

    /// <summary>Khởi tạo AdminAtlasController.</summary>
    public AdminAtlasController(
        AdminAtlasService atlas,
        IYearlyStructuralShiftService shiftService,
        IMacroFlowService flowService,
        IProductCatalogService productService)
    {
        _atlas = atlas;
        _shiftService = shiftService;
        _flowService = flowService;
        _productService = productService;
    }

    /// <summary>Trả về thống kê tổng số quốc gia, tỉnh/bang, quận/huyện và xã/phường trong Atlas.</summary>
    [HttpGet("summary")]
    public IActionResult GetSummary() => Ok(_atlas.GetSummary());

    /// <summary>Lấy danh sách Tỉnh/Bang cấp 2 thuộc một quốc gia (VD: VN, US, CN, RU, MX...).</summary>
    [HttpGet("countries/{countryCode}/provinces")]
    public IActionResult GetProvinces(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return BadRequest(new { message = "Mã quốc gia không được để trống." });
        }

        var items = _atlas.GetProvinces(countryCode);
        if (items.Count == 0 && _atlas.ResolveUnit(countryCode) == null)
        {
            return NotFound(new { message = $"Không tìm thấy quốc gia '{countryCode}'." });
        }
        return Ok(items);
    }

    /// <summary>Lấy danh sách Quận/Huyện/Thành phố cấp 3 thuộc một Tỉnh hoặc Bang.</summary>
    [HttpGet("provinces/{provinceCode}/districts")]
    public IActionResult GetDistricts(string provinceCode)
    {
        if (string.IsNullOrWhiteSpace(provinceCode))
        {
            return BadRequest(new { message = "Mã tỉnh/bang không được để trống." });
        }

        var items = _atlas.GetDistricts(provinceCode);
        if (items.Count == 0 && _atlas.ResolveUnit(provinceCode) == null)
        {
            return NotFound(new { message = $"Không tìm thấy tỉnh/bang '{provinceCode}'." });
        }
        return Ok(items);
    }

    /// <summary>Lấy danh sách Xã/Phường/Đặc khu/KCN cấp 4 thuộc một Quận/Huyện.</summary>
    [HttpGet("districts/{districtCode}/wards")]
    public IActionResult GetWards(string districtCode)
    {
        if (string.IsNullOrWhiteSpace(districtCode))
        {
            return BadRequest(new { message = "Mã quận/huyện không được để trống." });
        }

        var items = _atlas.GetWards(districtCode);
        if (items.Count == 0 && _atlas.ResolveUnit(districtCode) == null)
        {
            return NotFound(new { message = $"Không tìm thấy quận/huyện '{districtCode}'." });
        }
        return Ok(items);
    }

    /// <summary>
    /// Tìm kiếm nhanh xã/phường/KCN/tỉnh/bang toàn cầu (hỗ trợ tiếng Việt không dấu và OSM live khi live=true).
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        [FromQuery] string? country = null,
        [FromQuery] bool live = false,
        [FromQuery] int limit = 25,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return BadRequest(new { message = "Tham số tìm kiếm 'q' không được để trống." });
        }

        string trimmedQ = q.Trim();
        if (trimmedQ.Length > 120)
        {
            return BadRequest(new { message = "Từ khóa tìm kiếm 'q' không được vượt quá 120 ký tự." });
        }

        int safeLimit = Math.Clamp(limit, 1, 50);
        var localHits = _atlas.SearchLocal(trimmedQ, country, safeLimit);

        if (!live || localHits.Count >= safeLimit)
        {
            return Ok(localHits);
        }

        List<AdminSearchHitDto> liveHits;
        try
        {
            liveHits = await _atlas.SearchGlobalLiveAsync(trimmedQ, country, Math.Min(10, safeLimit), ct);
        }
        catch (LiveAtlasUpstreamException ex)
        {
            int status = ex.StatusCode == StatusCodes.Status429TooManyRequests ? StatusCodes.Status429TooManyRequests
                : ex.StatusCode is 429 or 503 or 504 ? ex.StatusCode
                : StatusCodes.Status503ServiceUnavailable;
            return StatusCode(status, new
            {
                message = ex.Message,
                localItems = localHits
            });
        }

        if (liveHits.Count == 0)
        {
            return Ok(localHits);
        }

        var seen = localHits.Select(x => x.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var merged = new List<AdminSearchHitDto>(localHits);
        foreach (var hit in liveHits)
        {
            if (seen.Add(hit.Code))
            {
                merged.Add(hit);
            }
            if (merged.Count >= safeLimit) break;
        }

        return Ok(merged);
    }

    /// <summary>
    /// Lấy hồ sơ địa bàn hành chính chi tiết (đường dẫn, tọa độ, KCN, luồng tiền, dòng chảy vào/ra và tái cấu trúc tổ chức).
    /// </summary>
    [HttpGet("location/{code}")]
    public async Task<IActionResult> GetLocationProfile(
        string code,
        [FromQuery] int year = 2026,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Mã địa bàn không được để trống." });
        }

        var unit = _atlas.ResolveUnit(code);
        if (unit == null)
        {
            return NotFound(new { message = $"Không tìm thấy đơn vị hành chính '{code}'." });
        }

        var rawFlows = await _flowService.GetFlowsAsync(year, "ALL", null, null, null, ct);
        var enrichedFlows = await _productService.EnrichFlowEdgesAsync(rawFlows, ct);

        var profile = _atlas.GetLocationCapitalProfile(unit.Code, year, enrichedFlows);
        if (profile == null)
        {
            return NotFound(new { message = $"Không tìm thấy hồ sơ vốn cho '{code}'." });
        }

        return Ok(profile);
    }

    /// <summary>
    /// Dự báo chuyển dịch cơ cấu từng năm (2026–2036) cho bất kỳ Quốc gia, Tỉnh/Bang, Quận/Huyện hoặc Xã/Phường nào.
    /// </summary>
    [HttpGet("/api/v1/regions/{code}/yearly-shift")]
    public async Task<IActionResult> GetYearlyShift(
        string code,
        [FromQuery] int fromYear = 2026,
        [FromQuery] int toYear = 2036,
        [FromQuery] string scenario = "baseline",
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Mã địa bàn không được để trống." });
        }

        if (!YearlyStructuralShiftService.IsValidScenario(scenario))
        {
            return BadRequest(new
            {
                message = $"Kịch bản '{scenario}' không hợp lệ. Giá trị cho phép: baseline, optimistic, stress."
            });
        }

        var result = await _shiftService.ComputeYearlyShiftAsync(code, fromYear, toYear, scenario, ct);
        if (result == null)
        {
            return NotFound(new { message = $"Không tìm thấy địa bàn '{code}'." });
        }

        return Ok(result);
    }
}
