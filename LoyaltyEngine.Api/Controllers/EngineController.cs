using LoyaltyEngine.Core.DTOs;
using LoyaltyEngine.Core.Enums;
using LoyaltyEngine.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltyEngine.Api.Controllers;

[ApiController]
[Route("api/engine")]
[Tags("Engine — Policy Evaluation")]
public class EngineController : ControllerBase
{
    private readonly IEngineService _engine;

    public EngineController(IEngineService engine)
    {
        _engine = engine;
    }

    /// <summary>Aktif loyalty policy'leri listeler. type=1 Earning, type=2 Usage.</summary>
    [HttpGet("policies/active")]
    public async Task<IActionResult> GetActivePolicies([FromQuery] PolicyType? type = null)
    {
        var result = await _engine.GetActivePoliciesAsync(type);
        return Ok(result);
    }

    /// <summary>
    /// Sepet için kazanım hesaplar. baseEarningPoints, segment bazlı base puan miktarıdır.
    /// Aktif earning policy'leri uygulanarak bonus puanlar ve toplam döner.
    /// </summary>
    [HttpPost("calculate/earning")]
    public async Task<IActionResult> CalculateEarning([FromBody] CalculateEarningRequest request)
    {
        var result = await _engine.CalculateEarningAsync(request);
        return Ok(result);
    }

    /// <summary>
    /// Müşterinin valuablePointBalance'ını sepette kullanım seçeneklerini hesaplar.
    /// Her uygulanabilir policy için kesilecek puan, indirim tutarı ve ödenecek net tutar döner.
    /// </summary>
    [HttpPost("calculate/usage")]
    public async Task<IActionResult> CalculateUsage([FromBody] CalculateUsageRequest request)
    {
        var result = await _engine.CalculateUsageAsync(request);
        return Ok(result);
    }

    /// <summary>Sepete uygulanabilir earning policy listesini döner (hesaplama yapmaz).</summary>
    [HttpPost("evaluate/earning")]
    public async Task<IActionResult> EvaluateEarning([FromBody] EvaluateRequest request)
    {
        var result = await _engine.EvaluateEarningAsync(request);
        return Ok(result);
    }

    /// <summary>Sepete uygulanabilir usage policy listesini döner (hesaplama yapmaz).</summary>
    [HttpPost("evaluate/usage")]
    public async Task<IActionResult> EvaluateUsage([FromBody] EvaluateRequest request)
    {
        var result = await _engine.EvaluateUsageAsync(request);
        return Ok(result);
    }
}
