using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.DTOs;

public record LoyaltyPolicyListDto(
    Guid Id,
    string StoreId,
    string Code,
    string? ExternalCode,
    PolicyType PolicyType,
    DateTime? StartDate,
    DateTime? EndDate,
    int Priority,
    bool IsActive,
    PolicyStatus Status,
    DateTime CreatedAt
);

public record LoyaltyPolicyDetailDto(
    Guid Id,
    string StoreId,
    string Code,
    string? ExternalCode,
    string? StorefrontDescription,
    PolicyType PolicyType,
    bool ShowOnProductDetailEvenIfConditionNotMet,
    DateTime? StartDate,
    DateTime? EndDate,
    int Priority,
    bool IsActive,
    PolicyStatus Status,
    bool AppliedProductsSameAsTrigger,
    string CreatedBy,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<ConditionDto> Conditions,
    List<ActionDto> Actions,
    List<ApprovalDto> Approvals
);

public record ConditionDto(
    Guid Id,
    ConditionType ConditionType,
    string Code,
    string? SecondaryCode,
    string Operator,
    string Value
);

public record ActionDto(
    Guid Id,
    ActionType ActionType,
    string? ApplicablePriceType,
    decimal? Rate,
    int? PointsToUse,
    decimal? PointValueEquivalent,
    decimal? MaxValue,
    bool IsRollingDiscount,
    bool InstallmentAsCash
);

public record ApprovalDto(
    Guid Id,
    string RequestedBy,
    string? FirstApprovalBy,
    DateTime? FirstApprovalAt,
    string? SecondApprovalBy,
    DateTime? SecondApprovalAt,
    ApprovalStatus Status,
    string? Notes,
    DateTime CreatedAt
);

public record CreateLoyaltyPolicyRequest(
    string StoreId,
    string Code,
    string? ExternalCode,
    string? StorefrontDescription,
    PolicyType PolicyType,
    bool ShowOnProductDetailEvenIfConditionNotMet,
    DateTime? StartDate,
    DateTime? EndDate,
    int Priority,
    bool IsActive,
    bool AppliedProductsSameAsTrigger,
    List<CreateConditionRequest> Conditions,
    List<CreateActionRequest> Actions
);

public record UpdateLoyaltyPolicyRequest(
    string StoreId,
    string Code,
    string? ExternalCode,
    string? StorefrontDescription,
    PolicyType PolicyType,
    bool ShowOnProductDetailEvenIfConditionNotMet,
    DateTime? StartDate,
    DateTime? EndDate,
    int Priority,
    bool IsActive,
    bool AppliedProductsSameAsTrigger,
    List<CreateConditionRequest> Conditions,
    List<CreateActionRequest> Actions
);

public record CreateConditionRequest(
    ConditionType ConditionType,
    string Code,
    string? SecondaryCode,
    string Operator,
    string Value
);

public record CreateActionRequest(
    ActionType ActionType,
    string? ApplicablePriceType,
    decimal? Rate,
    int? PointsToUse,
    decimal? PointValueEquivalent,
    decimal? MaxValue,
    bool IsRollingDiscount,
    bool InstallmentAsCash
);

public record SubmitApprovalRequest(string RequestedBy);
public record ApproveRequest(string Notes = "");
public record RejectRequest(string Notes);
