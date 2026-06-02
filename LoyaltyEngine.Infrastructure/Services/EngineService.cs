using LoyaltyEngine.Core.DTOs;
using LoyaltyEngine.Core.Entities;
using LoyaltyEngine.Core.Enums;
using LoyaltyEngine.Core.Interfaces;

namespace LoyaltyEngine.Infrastructure.Services;

public class EngineService : IEngineService
{
    private readonly ILoyaltyPolicyRepository _repo;

    public EngineService(ILoyaltyPolicyRepository repo)
    {
        _repo = repo;
    }

    public async Task<List<LoyaltyPolicyListDto>> GetActivePoliciesAsync(PolicyType? type = null)
    {
        if (type.HasValue)
        {
            var typed = await _repo.GetActivePoliciesByTypeAsync(type.Value);
            return typed.Select(MapToListDto).ToList();
        }

        var earning = await _repo.GetActivePoliciesByTypeAsync(PolicyType.Earning);
        var usage = await _repo.GetActivePoliciesByTypeAsync(PolicyType.Usage);
        return earning.Concat(usage).Select(MapToListDto).ToList();
    }

    // ── Legacy evaluate (returns applicable policies without calculated values) ─

    public async Task<EvaluateEarningResponse> EvaluateEarningAsync(EvaluateRequest request)
    {
        var policies = await _repo.GetActivePoliciesByTypeAsync(PolicyType.Earning);
        var applicable = new List<ApplicableEarningPolicy>();

        foreach (var policy in policies)
        {
            if (!MeetsConditions(policy, ToConditionContext(request))) continue;

            var actions = policy.Actions.Select(a => new EarningActionResult(
                a.ActionType,
                a.Rate,
                a.InstallmentAsCash,
                BuildEarningDescription(a, request.InstallmentCount)
            )).ToList();

            applicable.Add(new ApplicableEarningPolicy(policy.Id, policy.Code, policy.Priority, actions));
        }

        return new EvaluateEarningResponse(applicable.OrderBy(x => x.Priority).ToList());
    }

    public async Task<EvaluateUsageResponse> EvaluateUsageAsync(EvaluateRequest request)
    {
        var policies = await _repo.GetActivePoliciesByTypeAsync(PolicyType.Usage);
        var applicable = new List<ApplicableUsagePolicy>();

        foreach (var policy in policies)
        {
            if (!MeetsConditions(policy, ToConditionContext(request))) continue;

            var usageOptions = BuildUsageOptions(policy, request.PaidTotal, request.LoyaltyBalance.ValuablePoints);

            if (usageOptions.Any())
                applicable.Add(new ApplicableUsagePolicy(policy.Id, policy.Code, policy.Priority, usageOptions));
        }

        return new EvaluateUsageResponse(applicable.OrderBy(x => x.Priority).ToList());
    }

    // ── Calculate earning — returns actual bonus point amounts ───────────────

    public async Task<CalculateEarningResponse> CalculateEarningAsync(CalculateEarningRequest request)
    {
        var ctx = new ConditionContext(
            request.CustomerId, request.CrmId, request.CustomerSegments,
            request.CartItems, request.PaidTotal, request.PaymentType, request.InstallmentCount);

        var policies = await _repo.GetActivePoliciesByTypeAsync(PolicyType.Earning);
        var breakdown = new List<EarningPolicyBreakdown>();
        decimal bonusPoints = 0m;
        bool installmentAsCashApplied = false;

        foreach (var policy in policies.OrderBy(p => p.Priority))
        {
            if (!MeetsConditions(policy, ctx)) continue;

            foreach (var action in policy.Actions)
            {
                if (action.ActionType == ActionType.BonusPointRate && action.Rate.HasValue)
                {
                    // Bonus = baseEarningPoints * (rate / 100)
                    var bonus = Math.Round(request.BaseEarningPoints * (action.Rate.Value / 100m), 2);
                    bonusPoints += bonus;
                    breakdown.Add(new EarningPolicyBreakdown(
                        policy.Id, policy.Code, ActionType.BonusPointRate,
                        action.Rate, bonus,
                        $"+{action.Rate}% bonus on {request.BaseEarningPoints} base points = +{bonus} pts"));
                }
                else if (action.ActionType == ActionType.InstallmentAsCash
                         && action.InstallmentAsCash
                         && request.InstallmentCount > 1)
                {
                    installmentAsCashApplied = true;
                    breakdown.Add(new EarningPolicyBreakdown(
                        policy.Id, policy.Code, ActionType.InstallmentAsCash,
                        null, 0,
                        $"Installment purchase treated as cash — full points applied"));
                }
            }
        }

        var total = Math.Round(request.BaseEarningPoints + bonusPoints, 2);
        return new CalculateEarningResponse(request.BaseEarningPoints, bonusPoints, total, installmentAsCashApplied, breakdown);
    }

    // ── Calculate usage — returns exact discount amounts ────────────────

    public async Task<CalculateUsageResponse> CalculateUsageAsync(CalculateUsageRequest request)
    {
        var ctx = new ConditionContext(
            request.CustomerId, request.CrmId, request.CustomerSegments,
            request.CartItems, request.PaidTotal, request.PaymentType, request.InstallmentCount);

        var policies = await _repo.GetActivePoliciesByTypeAsync(PolicyType.Usage);
        var options = new List<UsageCalculationOption>();

        foreach (var policy in policies.OrderBy(p => p.Priority))
        {
            if (!MeetsConditions(policy, ctx)) continue;

            foreach (var action in policy.Actions.Where(a => a.ActionType == ActionType.PointUsage && a.PointsToUse.HasValue))
            {
                var pointsNeeded = action.PointsToUse!.Value;
                var valuePerUse = action.PointValueEquivalent ?? 0m;

                if (request.ValuablePointBalance < pointsNeeded) continue;

                int rollingCount = 1;
                if (action.IsRollingDiscount && valuePerUse > 0)
                {
                    // How many full applications fit within paid total
                    rollingCount = (int)Math.Floor(request.PaidTotal / valuePerUse);
                    rollingCount = Math.Max(1, rollingCount);

                    // Also cap by how many times the customer can afford with their balance
                    int affordableCount = request.ValuablePointBalance / pointsNeeded;
                    rollingCount = Math.Min(rollingCount, affordableCount);
                }

                int totalPointsToDeduct = pointsNeeded * rollingCount;
                decimal totalDiscount = valuePerUse * rollingCount;

                if (action.MaxValue.HasValue)
                    totalDiscount = Math.Min(totalDiscount, action.MaxValue.Value);

                var netPayable = Math.Max(0m, request.PaidTotal - totalDiscount);

                var desc = action.IsRollingDiscount
                    ? $"{pointsNeeded} pts × {rollingCount} = {totalPointsToDeduct} pts deducted → {totalDiscount} TL off ({netPayable} TL payable)"
                    : $"{pointsNeeded} pts → {totalDiscount} TL off ({netPayable} TL payable)";

                options.Add(new UsageCalculationOption(
                    policy.Id, policy.Code,
                    totalPointsToDeduct, totalDiscount,
                    action.IsRollingDiscount, rollingCount,
                    netPayable, desc));
            }
        }

        return new CalculateUsageResponse(request.ValuablePointBalance, request.PaidTotal, options);
    }

    // ── Condition evaluation ─────────────────────────────────────────────────

    private record ConditionContext(
        string CustomerId, string? CrmId, List<string> CustomerSegments,
        List<CartItem> CartItems, decimal PaidTotal, string? PaymentType, int InstallmentCount);

    private static ConditionContext ToConditionContext(EvaluateRequest r) =>
        new(r.CustomerId, r.CrmId, r.CustomerSegments, r.CartItems, r.PaidTotal, r.PaymentType, r.InstallmentCount);

    private static bool MeetsConditions(LoyaltyPolicy policy, ConditionContext ctx)
    {
        var triggerProducts = policy.Conditions.Where(c => c.ConditionType == ConditionType.TriggerProduct).ToList();
        if (triggerProducts.Any() && !triggerProducts.All(c => MatchesProductCondition(c, ctx.CartItems)))
            return false;

        var itemTagConditions = policy.Conditions.Where(c => c.ConditionType == ConditionType.ItemTag).ToList();
        if (itemTagConditions.Any() && !itemTagConditions.All(c => MatchesItemTagCondition(c, ctx.CartItems)))
            return false;

        var segmentConditions = policy.Conditions.Where(c => c.ConditionType == ConditionType.CustomerSegment).ToList();
        if (segmentConditions.Any())
        {
            var required = segmentConditions
                .SelectMany(c => c.Value.Split(';', StringSplitOptions.RemoveEmptyEntries))
                .ToList();
            if (!required.All(seg => ctx.CustomerSegments.Contains(seg, StringComparer.OrdinalIgnoreCase)))
                return false;
        }

        var crmConditions = policy.Conditions.Where(c => c.ConditionType == ConditionType.CrmId).ToList();
        if (crmConditions.Any() && !string.IsNullOrEmpty(ctx.CrmId))
        {
            var allowedIds = crmConditions
                .SelectMany(c => c.Value.Split(';', StringSplitOptions.RemoveEmptyEntries))
                .ToList();
            if (!allowedIds.Contains(ctx.CrmId, StringComparer.OrdinalIgnoreCase))
                return false;
        }

        foreach (var condition in policy.Conditions.Where(c => c.ConditionType == ConditionType.TriggerCondition))
        {
            if (!EvaluateTriggerCondition(condition, ctx))
                return false;
        }

        return true;
    }

    private static bool MatchesItemTagCondition(LoyaltyPolicyCondition condition, List<CartItem> items)
    {
        var requiredTags = condition.Value.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim()).ToList();

        return condition.Operator switch
        {
            "=" or "in" => items.Any(item =>
                requiredTags.Any(tag => item.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase))),
            "!=" or "not-in" => items.All(item =>
                requiredTags.All(tag => !item.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase))),
            _ => false
        };
    }

    private static bool MatchesProductCondition(LoyaltyPolicyCondition condition, List<CartItem> items)
    {
        var attributeCode = condition.SecondaryCode ?? condition.Code;

        return items.Any(item =>
        {
            var attr = item.Attributes.FirstOrDefault(a =>
                string.Equals(a.Code, attributeCode, StringComparison.OrdinalIgnoreCase));

            if (attr is null) return false;

            var attrValue = attr.Value;
            return condition.Operator switch
            {
                "=" => string.Equals(attrValue, condition.Value, StringComparison.OrdinalIgnoreCase),
                "!=" => !string.Equals(attrValue, condition.Value, StringComparison.OrdinalIgnoreCase),
                "in" => condition.Value.Split(';').Any(v => string.Equals(v.Trim(), attrValue, StringComparison.OrdinalIgnoreCase)),
                "not-in" => !condition.Value.Split(';').Any(v => string.Equals(v.Trim(), attrValue, StringComparison.OrdinalIgnoreCase)),
                _ => false
            };
        });
    }

    private static bool EvaluateTriggerCondition(LoyaltyPolicyCondition condition, ConditionContext ctx)
    {
        decimal actual = condition.Code switch
        {
            "paid-total" => ctx.PaidTotal,
            _ => 0
        };

        if (!decimal.TryParse(condition.Value, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var threshold)) return false;

        return condition.Operator switch
        {
            ">=" => actual >= threshold,
            "<=" => actual <= threshold,
            ">" => actual > threshold,
            "<" => actual < threshold,
            "=" => actual == threshold,
            _ => false
        };
    }

    private static List<UsageOption> BuildUsageOptions(LoyaltyPolicy policy, decimal paidTotal, int valuablePoints)
    {
        return policy.Actions
            .Where(a => a.ActionType == ActionType.PointUsage && a.PointsToUse.HasValue)
            .Select(a =>
            {
                var pointsNeeded = a.PointsToUse!.Value;
                var valuePerUsage = a.PointValueEquivalent ?? 0;
                int rollingCount = 1;

                if (a.IsRollingDiscount && valuePerUsage > 0)
                {
                    rollingCount = (int)Math.Floor(paidTotal / valuePerUsage);
                    rollingCount = Math.Max(1, rollingCount);
                    if (valuablePoints > 0 && pointsNeeded > 0)
                        rollingCount = Math.Min(rollingCount, valuablePoints / pointsNeeded);
                }

                var totalDiscount = valuePerUsage * rollingCount;
                if (a.MaxValue.HasValue)
                    totalDiscount = Math.Min(totalDiscount, a.MaxValue.Value);

                return new UsageOption(pointsNeeded, valuePerUsage, a.MaxValue, a.IsRollingDiscount, rollingCount, totalDiscount);
            }).ToList();
    }

    private static string BuildEarningDescription(LoyaltyPolicyAction action, int installmentCount) =>
        action.ActionType switch
        {
            ActionType.BonusPointRate => $"+{action.Rate}% bonus points on current points",
            ActionType.InstallmentAsCash when installmentCount > 1 =>
                $"Earn full points on {installmentCount}-installment purchase",
            ActionType.InstallmentAsCash => "Earn full points on installment purchase",
            _ => string.Empty
        };

    private static LoyaltyPolicyListDto MapToListDto(LoyaltyPolicy p) => new(
        p.Id, p.StoreId, p.Code, p.ExternalCode, p.PolicyType,
        p.StartDate, p.EndDate, p.Priority, p.IsActive, p.Status, p.CreatedAt);
}
