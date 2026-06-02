using LoyaltyEngine.Core.Enums;
using LoyaltyEngine.Core.Interfaces;
using LoyaltyEngine.Infrastructure.Services;
using LoyaltyEngine.Tests.Helpers;
using Moq;

namespace LoyaltyEngine.Tests;

public class EngineService_UsageTests
{
    private static EngineService Setup(params PolicyBuilder[] builders)
    {
        var policies = builders.Select(b => b.WithType(PolicyType.Usage).Build()).ToList();
        var repo = new Mock<ILoyaltyPolicyRepository>();
        repo.Setup(r => r.GetActivePoliciesByTypeAsync(PolicyType.Usage)).ReturnsAsync(policies);
        repo.Setup(r => r.GetActivePoliciesByTypeAsync(PolicyType.Earning)).ReturnsAsync([]);
        return new EngineService(repo.Object);
    }

    // ── Tek kullanım ─────────────────────────────────────────────────────────

    [Fact]
    public async Task SingleUse_100Pts_5000TL_Returns5000Discount()
    {
        // Excel: "100 puan = 100 + 4900 = 5.000 TL değerinde indirim"
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(pointsToUse: 100, valueEquivalent: 5_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 10_000, valuablePointBalance: 500));

        Assert.Single(result.Options);
        var opt = result.Options[0];
        Assert.Equal(100, opt.PointsToDeduct);
        Assert.Equal(5_000, opt.DiscountAmount);
        Assert.Equal(5_000, opt.NetPayable);
        Assert.Equal(1, opt.RollingCount);
    }

    [Fact]
    public async Task SingleUse_NetPayable_NeverNegative()
    {
        // İndirim sepet tutarından büyükse net ödenecek 0 olmalı
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(pointsToUse: 100, valueEquivalent: 15_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 10_000, valuablePointBalance: 500));

        Assert.Equal(0, result.Options[0].NetPayable);
    }

    [Fact]
    public async Task NotEnoughPoints_OptionNotReturned()
    {
        // 100 puan gerekli ama müşteride 50 puan var
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(pointsToUse: 100, valueEquivalent: 5_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 10_000, valuablePointBalance: 50));

        Assert.Empty(result.Options);
    }

    [Fact]
    public async Task ExactPoints_OptionReturned()
    {
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(pointsToUse: 100, valueEquivalent: 5_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 10_000, valuablePointBalance: 100));

        Assert.Single(result.Options);
        Assert.Equal(100, result.Options[0].PointsToDeduct);
    }

    // ── Rolling (Katlı) ──────────────────────────────────────────────────────

    [Fact]
    public async Task Rolling_FloorPaidTotalByValue_CorrectCount()
    {
        // Excel: "Her 5.000 TL'de 100 puan → 5.000 TL indirim"
        // 15.000 TL sepet → floor(15000 / 5000) = 3 kat
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(
                pointsToUse: 100, valueEquivalent: 5_000, rolling: true));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 15_000, valuablePointBalance: 1_000));

        Assert.Equal(3, result.Options[0].RollingCount);
        Assert.Equal(300, result.Options[0].PointsToDeduct);
        Assert.Equal(15_000, result.Options[0].DiscountAmount);
        Assert.Equal(0, result.Options[0].NetPayable);
    }

    [Fact]
    public async Task Rolling_CappedByCustomerBalance()
    {
        // Müşteride 150 puan var, her tur 100 puan → max 1 tur
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(
                pointsToUse: 100, valueEquivalent: 5_000, rolling: true));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 25_000, valuablePointBalance: 150));

        Assert.Equal(1, result.Options[0].RollingCount);
        Assert.Equal(100, result.Options[0].PointsToDeduct);
    }

    [Fact]
    public async Task Rolling_CappedByMaxValue()
    {
        // Excel: max indirim sınırı olan kampanya
        // 3 tur × 5.000 = 15.000 TL ama maxValue = 8.000
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(
                pointsToUse: 100, valueEquivalent: 5_000, maxValue: 8_000, rolling: true));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 15_000, valuablePointBalance: 1_000));

        Assert.Equal(8_000, result.Options[0].DiscountAmount);
    }

    [Fact]
    public async Task Rolling_NotEnoughPoints_NotReturned()
    {
        // Rolling kampanya ama hiç puanı yetmiyor
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(
                pointsToUse: 100, valueEquivalent: 5_000, rolling: true));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 15_000, valuablePointBalance: 50));

        Assert.Empty(result.Options);
    }

    // ── Koşullu kullanım ─────────────────────────────────────────────────────

    [Fact]
    public async Task Usage_SegmentCondition_Matches_ReturnsOption()
    {
        var engine = Setup(
            new PolicyBuilder()
                .WithSegmentCondition("CLUB")
                .WithPointUsageAction(pointsToUse: 100, valueEquivalent: 5_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(valuablePointBalance: 500, segments: ["CLUB"]));

        Assert.Single(result.Options);
    }

    [Fact]
    public async Task Usage_SegmentCondition_NoMatch_NoOption()
    {
        var engine = Setup(
            new PolicyBuilder()
                .WithSegmentCondition("CLUB")
                .WithPointUsageAction(pointsToUse: 100, valueEquivalent: 5_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(valuablePointBalance: 500, segments: ["VIP"]));

        Assert.Empty(result.Options);
    }

    [Fact]
    public async Task Usage_PaidTotalCondition_BelowThreshold_NoOption()
    {
        // Excel: "10.000 TL AV'DE" — minimum sepet tutarı şartı
        var engine = Setup(
            new PolicyBuilder()
                .WithPaidTotalCondition(">=", 10_000)
                .WithPointUsageAction(pointsToUse: 100, valueEquivalent: 5_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 5_000, valuablePointBalance: 500));

        Assert.Empty(result.Options);
    }

    [Fact]
    public async Task Usage_PaidTotalCondition_AboveThreshold_ReturnsOption()
    {
        var engine = Setup(
            new PolicyBuilder()
                .WithPaidTotalCondition(">=", 10_000)
                .WithPointUsageAction(pointsToUse: 100, valueEquivalent: 5_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 12_000, valuablePointBalance: 500));

        Assert.Single(result.Options);
    }

    // ── Çoklu policy ─────────────────────────────────────────────────────────

    [Fact]
    public async Task MultiplePolicies_AllApplicable_ReturnedAsSeparateOptions()
    {
        var engine = Setup(
            new PolicyBuilder().WithCode("P1").WithPointUsageAction(100, 5_000),
            new PolicyBuilder().WithCode("P2").WithPointUsageAction(50, 2_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 10_000, valuablePointBalance: 500));

        Assert.Equal(2, result.Options.Count);
    }

    [Fact]
    public async Task MultiplePolicies_OnlyApplicableOnesReturned()
    {
        // P1 için yeterli puan var, P2 için yok
        var engine = Setup(
            new PolicyBuilder().WithCode("P1").WithPointUsageAction(100, 5_000),
            new PolicyBuilder().WithCode("P2").WithPointUsageAction(1_000, 50_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 10_000, valuablePointBalance: 100));

        Assert.Single(result.Options);
        Assert.Equal("P1", result.Options[0].PolicyCode);
    }

    // ── Response alanları ────────────────────────────────────────────────────

    [Fact]
    public async Task Response_ContainsAvailablePointsAndPaidTotal()
    {
        var engine = Setup(
            new PolicyBuilder().WithPointUsageAction(100, 5_000));

        var result = await engine.CalculateUsageAsync(
            RequestBuilder.UsageRequest(paidTotal: 12_500, valuablePointBalance: 750));

        Assert.Equal(750, result.AvailablePoints);
        Assert.Equal(12_500, result.PaidTotal);
    }
}
