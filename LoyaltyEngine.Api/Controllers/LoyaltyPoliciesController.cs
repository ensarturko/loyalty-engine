using LoyaltyEngine.Core.DTOs;
using LoyaltyEngine.Core.Enums;
using LoyaltyEngine.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LoyaltyEngine.Api.Controllers;

[ApiController]
[Route("api/loyalty-policies")]
[Tags("Loyalty Policies — Backoffice")]
public class LoyaltyPoliciesController : ControllerBase
{
    private readonly ILoyaltyPolicyService _service;

    public LoyaltyPoliciesController(ILoyaltyPolicyService service)
    {
        _service = service;
    }

    /// <summary>Tüm loyalty policy'leri listeler. type, status ve isActive ile filtrelenebilir.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PolicyType? type = null,
        [FromQuery] PolicyStatus? status = null,
        [FromQuery] bool? isActive = null)
    {
        var result = await _service.GetPoliciesAsync(type, status, isActive);
        return Ok(result);
    }

    /// <summary>ID ile tek bir policy'nin detayını döner (conditions, actions, approval history dahil).</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try { return Ok(await _service.GetPolicyAsync(id)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    /// <summary>
    /// Yeni bir loyalty policy oluşturur. Oluşturulan policy Draft statüsünde başlar.
    /// X-User-Id header'ı oluşturan kullanıcının kimliğini belirler.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLoyaltyPolicyRequest request)
    {
        var userId = Request.Headers["X-User-Id"].FirstOrDefault() ?? "system";
        try
        {
            var result = await _service.CreatePolicyAsync(request, userId);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    /// <summary>
    /// Mevcut bir policy'yi günceller. Yalnızca Draft veya Rejected policy'ler güncellenebilir.
    /// X-User-Id header'ı zorunludur.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLoyaltyPolicyRequest request)
    {
        var userId = Request.Headers["X-User-Id"].FirstOrDefault() ?? "system";
        try { return Ok(await _service.UpdatePolicyAsync(id, request, userId)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    /// <summary>Policy'yi siler. Yalnızca Draft ve Rejected policy'ler silinebilir.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try { await _service.DeletePolicyAsync(id); return NoContent(); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    /// <summary>
    /// Policy'yi onaya gönderir. Status Draft → PendingApproval olur.
    /// requestedBy alanı onay isteyen kullanıcının ID'sidir.
    /// </summary>
    [HttpPost("{id:guid}/submit-approval")]
    public async Task<IActionResult> SubmitForApproval(Guid id, [FromBody] SubmitApprovalRequest request)
    {
        try { await _service.SubmitForApprovalAsync(id, request.RequestedBy); return Ok(new { message = "Submitted for approval" }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Policy'yi onaylar. Status PendingApproval → Approved olur ve engine'de aktif hale gelir.
    /// X-User-Id header'ı onaylayan kullanıcının kimliğidir — policy'yi submit eden kullanıcıdan farklı olmalıdır.
    /// </summary>
    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, [FromBody] ApproveRequest request)
    {
        var userId = Request.Headers["X-User-Id"].FirstOrDefault() ?? "system";
        try { await _service.ApproveAsync(id, userId, request.Notes); return Ok(new { message = "Approval recorded" }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Policy'yi reddeder. Status PendingApproval → Rejected olur.
    /// X-User-Id header'ı reddeden kullanıcının kimliğidir.
    /// notes alanına red gerekçesi yazılabilir.
    /// </summary>
    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectRequest request)
    {
        var userId = Request.Headers["X-User-Id"].FirstOrDefault() ?? "system";
        try { await _service.RejectAsync(id, userId, request.Notes); return Ok(new { message = "Policy rejected" }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
