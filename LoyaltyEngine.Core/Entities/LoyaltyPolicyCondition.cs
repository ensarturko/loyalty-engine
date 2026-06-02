using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.Entities;

public class LoyaltyPolicyCondition
{
    public Guid Id { get; set; }
    public Guid LoyaltyPolicyId { get; set; }
    public LoyaltyPolicy LoyaltyPolicy { get; set; } = null!;
    public ConditionType ConditionType { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? SecondaryCode { get; set; }
    public string Operator { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
