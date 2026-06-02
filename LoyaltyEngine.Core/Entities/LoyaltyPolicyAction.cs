using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.Entities;

public class LoyaltyPolicyAction
{
    public Guid Id { get; set; }
    public Guid LoyaltyPolicyId { get; set; }
    public LoyaltyPolicy LoyaltyPolicy { get; set; } = null!;
    public ActionType ActionType { get; set; }

    // EkPuanKazanimOrani
    public string? ApplicablePriceType { get; set; }
    public decimal? Rate { get; set; }

    // DegerliKullanim
    public int? PointsToUse { get; set; }
    public decimal? PointValueEquivalent { get; set; }
    public decimal? MaxValue { get; set; }
    public bool IsRollingDiscount { get; set; }

    // TaksitliPesinKadarKazan
    public bool InstallmentAsCash { get; set; }
}
