using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.DTOs;

public record EvaluateRequest(
    string CustomerId,
    string? CrmId,
    List<string> CustomerSegments,
    List<CartItem> CartItems,
    decimal PaidTotal,
    string? PaymentType,
    int InstallmentCount,
    LoyaltyBalance LoyaltyBalance
);

public record CartItem(
    string ProductId,
    List<CartItemAttribute> Attributes,
    List<string> Tags,
    decimal Price,
    int Quantity
);

public record CartItemAttribute(
    string Code,
    string Value
);

public record LoyaltyBalance(
    int TheOnePoints,
    int ValuablePoints
);

// ── Evaluate (applicable policy lists) ──────────────────────────────────────

public record EvaluateEarningResponse(
    List<ApplicableEarningPolicy> ApplicablePolicies
);

public record ApplicableEarningPolicy(
    Guid PolicyId,
    string PolicyCode,
    int Priority,
    List<EarningActionResult> Actions
);

public record EarningActionResult(
    ActionType ActionType,
    decimal? Rate,
    bool InstallmentAsCash,
    string Description
);

public record EvaluateUsageResponse(
    List<ApplicableUsagePolicy> ApplicablePolicies
);

public record ApplicableUsagePolicy(
    Guid PolicyId,
    string PolicyCode,
    int Priority,
    List<UsageOption> UsageOptions
);

public record UsageOption(
    int PointsToUse,
    decimal ValueEquivalent,
    decimal? MaxValue,
    bool IsRolling,
    int RollingCount,
    decimal TotalDiscount
);

// ── Calculate (actual computed values) ──────────────────────────────────────

public record CalculateEarningRequest(
    string CustomerId,
    string? CrmId,
    List<string> CustomerSegments,
    List<CartItem> CartItems,
    decimal PaidTotal,
    string? PaymentType,
    int InstallmentCount,
    decimal BaseEarningPoints
);

public record CalculateEarningResponse(
    decimal BaseEarningPoints,
    decimal BonusPoints,
    decimal TotalPoints,
    bool InstallmentAsCashApplied,
    List<EarningPolicyBreakdown> Breakdown
);

public record EarningPolicyBreakdown(
    Guid PolicyId,
    string PolicyCode,
    ActionType ActionType,
    decimal? Rate,
    decimal BonusPointsAwarded,
    string Description
);

public record CalculateUsageRequest(
    string CustomerId,
    string? CrmId,
    List<string> CustomerSegments,
    List<CartItem> CartItems,
    decimal PaidTotal,
    string? PaymentType,
    int InstallmentCount,
    int ValuablePointBalance
);

public record CalculateUsageResponse(
    int AvailablePoints,
    decimal PaidTotal,
    List<UsageCalculationOption> Options
);

public record UsageCalculationOption(
    Guid PolicyId,
    string PolicyCode,
    int PointsToDeduct,
    decimal DiscountAmount,
    bool IsRolling,
    int RollingCount,
    decimal NetPayable,
    string Description
);
