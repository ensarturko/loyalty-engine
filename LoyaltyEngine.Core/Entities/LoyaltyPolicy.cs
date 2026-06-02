using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.Entities;

public class LoyaltyPolicy
{
    public Guid Id { get; set; }
    public string StoreId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? ExternalCode { get; set; }
    public string? StorefrontDescription { get; set; }
    public PolicyType PolicyType { get; set; }
    public bool ShowOnProductDetailEvenIfConditionNotMet { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int Priority { get; set; } = 1;
    public bool IsActive { get; set; }
    public PolicyStatus Status { get; set; } = PolicyStatus.Draft;
    public bool AppliedProductsSameAsTrigger { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<LoyaltyPolicyCondition> Conditions { get; set; } = new List<LoyaltyPolicyCondition>();
    public ICollection<LoyaltyPolicyAction> Actions { get; set; } = new List<LoyaltyPolicyAction>();
    public ICollection<LoyaltyPolicyApproval> Approvals { get; set; } = new List<LoyaltyPolicyApproval>();
}
