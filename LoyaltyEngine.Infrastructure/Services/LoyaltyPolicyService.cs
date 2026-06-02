using LoyaltyEngine.Core.DTOs;
using LoyaltyEngine.Core.Entities;
using LoyaltyEngine.Core.Enums;
using LoyaltyEngine.Core.Interfaces;
using LoyaltyEngine.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LoyaltyEngine.Infrastructure.Services;

public class LoyaltyPolicyService : ILoyaltyPolicyService
{
    private readonly ILoyaltyPolicyRepository _repo;
    private readonly AppDbContext _db;

    public LoyaltyPolicyService(ILoyaltyPolicyRepository repo, AppDbContext db)
    {
        _repo = repo;
        _db = db;
    }

    public async Task<List<LoyaltyPolicyListDto>> GetPoliciesAsync(PolicyType? type = null, PolicyStatus? status = null, bool? isActive = null)
    {
        var policies = await _repo.GetAllAsync(type, status, isActive);
        return policies.Select(MapToListDto).ToList();
    }

    public async Task<LoyaltyPolicyDetailDto> GetPolicyAsync(Guid id)
    {
        var policy = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"LoyaltyPolicy {id} not found");
        return MapToDetailDto(policy);
    }

    public async Task<LoyaltyPolicyDetailDto> CreatePolicyAsync(CreateLoyaltyPolicyRequest request, string userId)
    {
        var existing = await _repo.GetByCodeAsync(request.Code);
        if (existing != null)
            throw new InvalidOperationException($"LoyaltyPolicy with code '{request.Code}' already exists");

        var policy = new LoyaltyPolicy
        {
            StoreId = request.StoreId,
            Code = request.Code,
            ExternalCode = request.ExternalCode,
            StorefrontDescription = request.StorefrontDescription,
            PolicyType = request.PolicyType,
            ShowOnProductDetailEvenIfConditionNotMet = request.ShowOnProductDetailEvenIfConditionNotMet,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Priority = request.Priority,
            IsActive = request.IsActive,
            AppliedProductsSameAsTrigger = request.AppliedProductsSameAsTrigger,
            Status = PolicyStatus.Draft,
            CreatedBy = userId,
            Conditions = request.Conditions.Select(MapCondition).ToList(),
            Actions = request.Actions.Select(MapAction).ToList()
        };

        var created = await _repo.CreateAsync(policy);
        return MapToDetailDto((await _repo.GetByIdAsync(created.Id))!);
    }

    public async Task<LoyaltyPolicyDetailDto> UpdatePolicyAsync(Guid id, UpdateLoyaltyPolicyRequest request, string userId)
    {
        var policy = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"LoyaltyPolicy {id} not found");

        var codeConflict = await _repo.GetByCodeAsync(request.Code);
        if (codeConflict != null && codeConflict.Id != id)
            throw new InvalidOperationException($"LoyaltyPolicy with code '{request.Code}' already exists");

        var wasApproved = policy.Status == PolicyStatus.Approved;

        policy.StoreId = request.StoreId;
        policy.Code = request.Code;
        policy.ExternalCode = request.ExternalCode;
        policy.StorefrontDescription = request.StorefrontDescription;
        policy.PolicyType = request.PolicyType;
        policy.ShowOnProductDetailEvenIfConditionNotMet = request.ShowOnProductDetailEvenIfConditionNotMet;
        policy.StartDate = request.StartDate;
        policy.EndDate = request.EndDate;
        policy.Priority = request.Priority;
        policy.AppliedProductsSameAsTrigger = request.AppliedProductsSameAsTrigger;

        // Onaylı policy düzenlenince Draft'a düşer ve pasif olur — tekrar onay gerekir
        if (wasApproved)
        {
            policy.Status = PolicyStatus.Draft;
            policy.IsActive = false;
        }
        else
        {
            policy.IsActive = request.IsActive;
        }

        await _db.LoyaltyPolicyConditions.Where(c => c.LoyaltyPolicyId == id).ExecuteDeleteAsync();
        await _db.LoyaltyPolicyActions.Where(a => a.LoyaltyPolicyId == id).ExecuteDeleteAsync();

        policy.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var newConditions = request.Conditions.Select(c => { var e = MapCondition(c); e.LoyaltyPolicyId = id; return e; }).ToList();
        var newActions = request.Actions.Select(a => { var e = MapAction(a); e.LoyaltyPolicyId = id; return e; }).ToList();
        await _db.LoyaltyPolicyConditions.AddRangeAsync(newConditions);
        await _db.LoyaltyPolicyActions.AddRangeAsync(newActions);
        await _db.SaveChangesAsync();
        return MapToDetailDto((await _repo.GetByIdAsync(id))!);
    }

    public async Task DeletePolicyAsync(Guid id)
    {
        var policy = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"LoyaltyPolicy {id} not found");

        if (policy.Status == PolicyStatus.Approved && policy.IsActive)
            throw new InvalidOperationException("Cannot delete an active approved policy");

        await _repo.DeleteAsync(id);
    }

    public async Task SubmitForApprovalAsync(Guid id, string userId)
    {
        var policy = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"LoyaltyPolicy {id} not found");

        if (policy.Status != PolicyStatus.Draft && policy.Status != PolicyStatus.Rejected)
            throw new InvalidOperationException("Only draft or rejected policies can be submitted for approval");

        policy.Status = PolicyStatus.PendingApproval;

        var approval = new LoyaltyPolicyApproval
        {
            Id = Guid.NewGuid(),
            LoyaltyPolicyId = id,
            RequestedBy = userId,
            Status = ApprovalStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.LoyaltyPolicyApprovals.Add(approval);
        await _repo.UpdateAsync(policy);
    }

    public async Task ApproveAsync(Guid id, string userId, string notes)
    {
        var policy = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"LoyaltyPolicy {id} not found");

        if (policy.Status != PolicyStatus.PendingApproval)
            throw new InvalidOperationException("Policy is not pending approval");

        var approval = policy.Approvals
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefault(x => x.Status == ApprovalStatus.Pending || x.Status == ApprovalStatus.FirstApproved)
            ?? throw new InvalidOperationException("No active approval request found");

        if (approval.RequestedBy == userId)
            throw new InvalidOperationException("The approver cannot be the same user who submitted the policy");

        approval.FirstApprovalBy = userId;
        approval.FirstApprovalAt = DateTime.UtcNow;
        approval.Status = ApprovalStatus.FullyApproved;
        approval.Notes = notes;
        policy.Status = PolicyStatus.Approved;

        await _db.SaveChangesAsync();
    }

    public async Task RejectAsync(Guid id, string userId, string notes)
    {
        var policy = await _repo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"LoyaltyPolicy {id} not found");

        if (policy.Status != PolicyStatus.PendingApproval)
            throw new InvalidOperationException("Policy is not pending approval");

        var approval = policy.Approvals.OrderByDescending(x => x.CreatedAt).First();
        approval.Status = ApprovalStatus.Rejected;
        approval.Notes = notes;
        policy.Status = PolicyStatus.Rejected;

        await _db.SaveChangesAsync();
    }

    private static LoyaltyPolicyListDto MapToListDto(LoyaltyPolicy p) => new(
        p.Id, p.StoreId, p.Code, p.ExternalCode, p.PolicyType,
        p.StartDate, p.EndDate, p.Priority, p.IsActive, p.Status, p.CreatedAt);

    private static LoyaltyPolicyDetailDto MapToDetailDto(LoyaltyPolicy p) => new(
        p.Id, p.StoreId, p.Code, p.ExternalCode, p.StorefrontDescription,
        p.PolicyType, p.ShowOnProductDetailEvenIfConditionNotMet,
        p.StartDate, p.EndDate, p.Priority, p.IsActive, p.Status,
        p.AppliedProductsSameAsTrigger, p.CreatedBy, p.CreatedAt, p.UpdatedAt,
        p.Conditions.Select(x => new ConditionDto(x.Id, x.ConditionType, x.Code, x.SecondaryCode, x.Operator, x.Value)).ToList(),
        p.Actions.Select(x => new ActionDto(x.Id, x.ActionType, x.ApplicablePriceType, x.Rate, x.PointsToUse, x.PointValueEquivalent, x.MaxValue, x.IsRollingDiscount, x.InstallmentAsCash)).ToList(),
        p.Approvals.OrderByDescending(x => x.CreatedAt).Select(x => new ApprovalDto(x.Id, x.RequestedBy, x.FirstApprovalBy, x.FirstApprovalAt, x.SecondApprovalBy, x.SecondApprovalAt, x.Status, x.Notes, x.CreatedAt)).ToList()
    );

    private static LoyaltyPolicyCondition MapCondition(CreateConditionRequest r) => new()
    {
        Id = Guid.NewGuid(),
        ConditionType = r.ConditionType,
        Code = r.Code,
        SecondaryCode = r.SecondaryCode,
        Operator = r.Operator,
        Value = r.Value
    };

    private static LoyaltyPolicyAction MapAction(CreateActionRequest r) => new()
    {
        Id = Guid.NewGuid(),
        ActionType = r.ActionType,
        ApplicablePriceType = r.ApplicablePriceType,
        Rate = r.Rate,
        PointsToUse = r.PointsToUse,
        PointValueEquivalent = r.PointValueEquivalent,
        MaxValue = r.MaxValue,
        IsRollingDiscount = r.IsRollingDiscount,
        InstallmentAsCash = r.InstallmentAsCash
    };
}
