using LoyaltyEngine.Core.Entities;
using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Tests.Helpers;

/// <summary>
/// Fluent builder — test policy'lerini hızlıca oluşturmak için.
/// </summary>
internal class PolicyBuilder
{
    private readonly LoyaltyPolicy _policy = new()
    {
        Id = Guid.NewGuid(),
        StoreId = "Beymen",
        Code = "TEST",
        PolicyType = PolicyType.Earning,
        Priority = 1,
        IsActive = true,
        Status = PolicyStatus.Approved,
        CreatedBy = "test",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
        Conditions = new List<LoyaltyPolicyCondition>(),
        Actions = new List<LoyaltyPolicyAction>(),
        Approvals = new List<LoyaltyPolicyApproval>(),
    };

    public PolicyBuilder WithCode(string code) { _policy.Code = code; return this; }
    public PolicyBuilder WithType(PolicyType type) { _policy.PolicyType = type; return this; }
    public PolicyBuilder WithPriority(int p) { _policy.Priority = p; return this; }

    public PolicyBuilder WithSegmentCondition(string segment, string op = "=")
    {
        _policy.Conditions.Add(new LoyaltyPolicyCondition
        {
            Id = Guid.NewGuid(), LoyaltyPolicyId = _policy.Id,
            ConditionType = ConditionType.CustomerSegment,
            Code = "Customer-Segment", Operator = op, Value = segment
        });
        return this;
    }

    public PolicyBuilder WithPaidTotalCondition(string op, decimal threshold)
    {
        _policy.Conditions.Add(new LoyaltyPolicyCondition
        {
            Id = Guid.NewGuid(), LoyaltyPolicyId = _policy.Id,
            ConditionType = ConditionType.TriggerCondition,
            Code = "paid-total", Operator = op,
            Value = threshold.ToString(System.Globalization.CultureInfo.InvariantCulture)
        });
        return this;
    }

    public PolicyBuilder WithItemAttributeCondition(string attributeCode, string op, string value)
    {
        _policy.Conditions.Add(new LoyaltyPolicyCondition
        {
            Id = Guid.NewGuid(), LoyaltyPolicyId = _policy.Id,
            ConditionType = ConditionType.TriggerProduct,
            Code = "item-attribute", SecondaryCode = attributeCode,
            Operator = op, Value = value
        });
        return this;
    }

    public PolicyBuilder WithItemTagCondition(string tag, string op = "in")
    {
        _policy.Conditions.Add(new LoyaltyPolicyCondition
        {
            Id = Guid.NewGuid(), LoyaltyPolicyId = _policy.Id,
            ConditionType = ConditionType.ItemTag,
            Code = "item-tag", Operator = op, Value = tag
        });
        return this;
    }

    public PolicyBuilder WithCrmIdCondition(string crmId)
    {
        _policy.Conditions.Add(new LoyaltyPolicyCondition
        {
            Id = Guid.NewGuid(), LoyaltyPolicyId = _policy.Id,
            ConditionType = ConditionType.CrmId,
            Code = "CRM-ID", Operator = "=", Value = crmId
        });
        return this;
    }

    public PolicyBuilder WithBonusRateAction(decimal rate)
    {
        _policy.Actions.Add(new LoyaltyPolicyAction
        {
            Id = Guid.NewGuid(), LoyaltyPolicyId = _policy.Id,
            ActionType = ActionType.BonusPointRate,
            ApplicablePriceType = "CurrentPointsOnTop",
            Rate = rate, IsRollingDiscount = false, InstallmentAsCash = false
        });
        return this;
    }

    public PolicyBuilder WithInstallmentAsCashAction()
    {
        _policy.Actions.Add(new LoyaltyPolicyAction
        {
            Id = Guid.NewGuid(), LoyaltyPolicyId = _policy.Id,
            ActionType = ActionType.InstallmentAsCash,
            InstallmentAsCash = true, IsRollingDiscount = false
        });
        return this;
    }

    public PolicyBuilder WithPointUsageAction(int pointsToUse, decimal valueEquivalent, decimal? maxValue = null, bool rolling = false)
    {
        _policy.Actions.Add(new LoyaltyPolicyAction
        {
            Id = Guid.NewGuid(), LoyaltyPolicyId = _policy.Id,
            ActionType = ActionType.PointUsage,
            PointsToUse = pointsToUse,
            PointValueEquivalent = valueEquivalent,
            MaxValue = maxValue,
            IsRollingDiscount = rolling,
            InstallmentAsCash = false
        });
        return this;
    }

    public LoyaltyPolicy Build() => _policy;
}
