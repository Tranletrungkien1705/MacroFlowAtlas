using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroFlowAtlas.Controllers;

/// <summary>
/// API Mô phỏng Cú sốc Vĩ mô &amp; Stress Test (USD/VND, Freight, Tariff, Oil, Lãi suất).
/// </summary>
[ApiController]
[Route("api/v1/simulator")]
public class ScenarioSimulatorController : ControllerBase
{
    private readonly MacroScenarioSimulatorService _simulator;

    public ScenarioSimulatorController(MacroScenarioSimulatorService simulator)
    {
        _simulator = simulator;
    }

    /// <summary>Lấy danh sách các kịch bản sốc mẫu sẵn sàng kích hoạt.</summary>
    [HttpGet("presets")]
    public IActionResult GetPresets()
    {
        return Ok(_simulator.GetPresets());
    }

    /// <summary>Chạy mô phỏng cú sốc vĩ mô thời gian thực lên 9 ngành và danh mục hàng hóa (không ghi đè DB).</summary>
    [Authorize]
    [HttpPost("shock")]
    public async Task<IActionResult> RunShockSimulation([FromBody] MacroShockRequest request, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var result = await _simulator.SimulateAsync(request ?? new MacroShockRequest(), ct);
        return Ok(result);
    }
}
