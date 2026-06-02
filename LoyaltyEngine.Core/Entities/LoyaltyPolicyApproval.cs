using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.Entities;

public class LoyaltyPolicyApproval
{
    public Guid Id { get; set; }
    public Guid LoyaltyPolicyId { get; set; }
    public LoyaltyPolicy LoyaltyPolicy { get; set; } = null!;
    public string RequestedBy { get; set; } = string.Empty;
    public string? FirstApprovalBy { get; set; }
    public DateTime? FirstApprovalAt { get; set; }
    public string? SecondApprovalBy { get; set; }
    public DateTime? SecondApprovalAt { get; set; }
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}
