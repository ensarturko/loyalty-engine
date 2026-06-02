using LoyaltyEngine.Core.Enums;
using LoyaltyEngine.Core.Interfaces;
using LoyaltyEngine.Infrastructure.Services;
using LoyaltyEngine.Tests.Helpers;
using Moq;

namespace LoyaltyEngine.Tests;

public class EngineService_EarningTests
{
    private static (EngineService engine, Mock<ILoyaltyPolicyRepository> repo) Setup(params PolicyBuilder[] builders)
    {
        var policies = builders.Select(b => b.Build()).ToList();
        var repo = new Mock<ILoyaltyPolicyRepository>();
        repo.Setup(r => r.GetActivePoliciesByTypeAsync(PolicyType.Earning)).ReturnsAsync(policies);
        repo.Setup(r => r.GetActivePoliciesByTypeAsync(PolicyType.Usage)).ReturnsAsync([]);
        return (new EngineService(repo.Object), repo);
    }

    // ── BonusPointRate ───────────────────────────────────────────────────────

    [Fact]
    public async Task BonusRate_NoConditions_AppliesBonus()
    {
        // Excel: "+%10 ek puan" — koşulsuz bonus
        var (engine, _) = Setup(
            new PolicyBuilder().WithBonusRateAction(10));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 500));

        Assert.Equal(500, result.BaseEarningPoints);
        Assert.Equal(50, result.BonusPoints);
        Assert.Equal(550, result.TotalPoints);
        Assert.Single(result.Breakdown);
    }

    [Fact]
    public async Task BonusRate_20Percent_On500Base_Returns100Bonus()
    {
        // Excel: "%20 ek puan" → 500 × 0.20 = 100
        var (engine, _) = Setup(
            new PolicyBuilder().WithBonusRateAction(20));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 500));

        Assert.Equal(100, result.BonusPoints);
        Assert.Equal(600, result.TotalPoints);
    }

    [Fact]
    public async Task BonusRate_BaseIsZero_BonusIsZero()
    {
        var (engine, _) = Setup(
            new PolicyBuilder().WithBonusRateAction(20));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 0));

        Assert.Equal(0, result.BonusPoints);
        Assert.Equal(0, result.TotalPoints);
    }

    [Fact]
    public async Task BonusRate_OverHundredPercent_AllowedByDesign()
    {
        // Backoffice'te "Over 100% allowed" etiketi var — desteklenmeli
        var (engine, _) = Setup(
            new PolicyBuilder().WithBonusRateAction(150));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 100));

        Assert.Equal(150, result.BonusPoints);
        Assert.Equal(250, result.TotalPoints);
    }

    [Fact]
    public async Task MultiplePolicies_BonusStacks()
    {
        // Excel: birden fazla aktif kampanya — puanlar toplanır
        var (engine, _) = Setup(
            new PolicyBuilder().WithCode("P1").WithBonusRateAction(10),
            new PolicyBuilder().WithCode("P2").WithBonusRateAction(20));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 1000));

        Assert.Equal(300, result.BonusPoints);   // 100 + 200
        Assert.Equal(1300, result.TotalPoints);
        Assert.Equal(2, result.Breakdown.Count);
    }

    [Fact]
    public async Task NoPolicies_ReturnsBasePoints()
    {
        var (engine, _) = Setup();

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 500));

        Assert.Equal(500, result.BaseEarningPoints);
        Assert.Equal(0, result.BonusPoints);
        Assert.Equal(500, result.TotalPoints);
        Assert.Empty(result.Breakdown);
    }

    // ── Koşul: CustomerSegment ───────────────────────────────────────────────

    [Fact]
    public async Task BonusRate_SegmentCondition_MatchingSegment_AppliesBonus()
    {
        // Excel: "VIP müşterilere +%10 ek puan"
        var (engine, _) = Setup(
            new PolicyBuilder().WithSegmentCondition("VIP").WithBonusRateAction(10));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 1000, segments: ["VIP"]));

        Assert.Equal(100, result.BonusPoints);
    }

    [Fact]
    public async Task BonusRate_SegmentCondition_WrongSegment_NoBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder().WithSegmentCondition("VIP").WithBonusRateAction(10));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 1000, segments: ["STANDARD"]));

        Assert.Equal(0, result.BonusPoints);
        Assert.Empty(result.Breakdown);
    }

    [Fact]
    public async Task BonusRate_SegmentCondition_NoSegmentSent_NoBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder().WithSegmentCondition("VIP").WithBonusRateAction(10));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 500, segments: []));

        Assert.Equal(0, result.BonusPoints);
    }

    // ── Koşul: PaidTotal ─────────────────────────────────────────────────────

    [Fact]
    public async Task BonusRate_PaidTotalCondition_Above_AppliesBonus()
    {
        // Excel: "10.000 TL üzeri alışverişte +%20 puan"
        var (engine, _) = Setup(
            new PolicyBuilder().WithPaidTotalCondition(">=", 10_000).WithBonusRateAction(20));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(paidTotal: 15_000, baseEarningPoints: 500));

        Assert.Equal(100, result.BonusPoints);
    }

    [Fact]
    public async Task BonusRate_PaidTotalCondition_Below_NoBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder().WithPaidTotalCondition(">=", 10_000).WithBonusRateAction(20));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(paidTotal: 5_000, baseEarningPoints: 500));

        Assert.Equal(0, result.BonusPoints);
    }

    // ── Koşul: ItemAttribute ─────────────────────────────────────────────────

    [Fact]
    public async Task BonusRate_ItemAttribute_Matches_AppliesBonus()
    {
        // Excel: "SS25 sezon ürünlerine +%15 puan"
        var (engine, _) = Setup(
            new PolicyBuilder()
                .WithItemAttributeCondition("season", "=", "SS25")
                .WithBonusRateAction(15));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(
                baseEarningPoints: 200,
                cartItems: [RequestBuilder.Item(attributes: new() { ["season"] = "SS25" })]));

        Assert.Equal(30, result.BonusPoints);
    }

    [Fact]
    public async Task BonusRate_ItemAttribute_NoMatch_NoBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder()
                .WithItemAttributeCondition("season", "=", "SS25")
                .WithBonusRateAction(15));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(
                baseEarningPoints: 200,
                cartItems: [RequestBuilder.Item(attributes: new() { ["season"] = "SS24" })]));

        Assert.Equal(0, result.BonusPoints);
    }

    [Fact]
    public async Task BonusRate_ItemAttribute_InOperator_AnyMatch_AppliesBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder()
                .WithItemAttributeCondition("brand", "in", "Beymen;BeymenClub")
                .WithBonusRateAction(10));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(
                baseEarningPoints: 500,
                cartItems: [RequestBuilder.Item(attributes: new() { ["brand"] = "BeymenClub" })]));

        Assert.Equal(50, result.BonusPoints);
    }

    // ── Koşul: ItemTag ───────────────────────────────────────────────────────

    [Fact]
    public async Task BonusRate_ItemTag_Matches_AppliesBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder()
                .WithItemTagCondition("sale")
                .WithBonusRateAction(10));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(
                baseEarningPoints: 300,
                cartItems: [RequestBuilder.Item(tags: ["sale", "new-season"])]));

        Assert.Equal(30, result.BonusPoints);
    }

    [Fact]
    public async Task BonusRate_ItemTag_NoMatch_NoBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder()
                .WithItemTagCondition("sale")
                .WithBonusRateAction(10));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(
                baseEarningPoints: 300,
                cartItems: [RequestBuilder.Item(tags: ["new-arrival"])]));

        Assert.Equal(0, result.BonusPoints);
    }

    // ── Koşul: CRM ID ────────────────────────────────────────────────────────

    [Fact]
    public async Task BonusRate_CrmIdCondition_Matches_AppliesBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder().WithCrmIdCondition("12345").WithBonusRateAction(20));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 500, crmId: "12345"));

        Assert.Equal(100, result.BonusPoints);
    }

    [Fact]
    public async Task BonusRate_CrmIdCondition_WrongId_NoBonus()
    {
        var (engine, _) = Setup(
            new PolicyBuilder().WithCrmIdCondition("12345").WithBonusRateAction(20));

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(baseEarningPoints: 500, crmId: "99999"));

        Assert.Equal(0, result.BonusPoints);
    }

    // ── InstallmentAsCash ────────────────────────────────────────────────────

    [Fact]
    public async Task InstallmentAsCash_WithInstallment_FlagSet()
    {
        // Excel: "taksitli alışverişte tam puan"
        var (engine, _) = Setup(
            new PolicyBuilder().WithInstallmentAsCashAction());

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(installmentCount: 12, baseEarningPoints: 500));

        Assert.True(result.InstallmentAsCashApplied);
    }

    [Fact]
    public async Task InstallmentAsCash_CashPayment_FlagNotSet()
    {
        var (engine, _) = Setup(
            new PolicyBuilder().WithInstallmentAsCashAction());

        var result = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(installmentCount: 1, baseEarningPoints: 500));

        Assert.False(result.InstallmentAsCashApplied);
    }

    // ── Kombine koşullar ─────────────────────────────────────────────────────

    [Fact]
    public async Task BonusRate_MultipleConditions_AllMustMatch()
    {
        // Hem VIP segmenti hem 10.000 TL üzeri gerekiyor
        var (engine, _) = Setup(
            new PolicyBuilder()
                .WithSegmentCondition("VIP")
                .WithPaidTotalCondition(">=", 10_000)
                .WithBonusRateAction(20));

        var matchResult = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(paidTotal: 15_000, baseEarningPoints: 500, segments: ["VIP"]));
        var noMatchResult = await engine.CalculateEarningAsync(
            RequestBuilder.EarningRequest(paidTotal: 15_000, baseEarningPoints: 500, segments: ["STANDARD"]));

        Assert.Equal(100, matchResult.BonusPoints);
        Assert.Equal(0, noMatchResult.BonusPoints);
    }
}
