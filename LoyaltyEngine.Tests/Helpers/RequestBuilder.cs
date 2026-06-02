using LoyaltyEngine.Core.DTOs;

namespace LoyaltyEngine.Tests.Helpers;

internal static class RequestBuilder
{
    public static CalculateEarningRequest EarningRequest(
        decimal paidTotal = 10_000,
        decimal baseEarningPoints = 500,
        int installmentCount = 1,
        List<string>? segments = null,
        string? crmId = null,
        List<CartItem>? cartItems = null) =>
        new(
            CustomerId: "test-customer",
            CrmId: crmId,
            CustomerSegments: segments ?? [],
            CartItems: cartItems ?? [],
            PaidTotal: paidTotal,
            PaymentType: "credit_card",
            InstallmentCount: installmentCount,
            BaseEarningPoints: baseEarningPoints
        );

    public static CalculateUsageRequest UsageRequest(
        decimal paidTotal = 10_000,
        int valuablePointBalance = 1000,
        List<string>? segments = null,
        string? crmId = null,
        List<CartItem>? cartItems = null) =>
        new(
            CustomerId: "test-customer",
            CrmId: crmId,
            CustomerSegments: segments ?? [],
            CartItems: cartItems ?? [],
            PaidTotal: paidTotal,
            PaymentType: "credit_card",
            InstallmentCount: 1,
            ValuablePointBalance: valuablePointBalance
        );

    public static CartItem Item(
        string productId = "P1",
        decimal price = 5_000,
        int quantity = 1,
        Dictionary<string, string>? attributes = null,
        List<string>? tags = null) =>
        new(
            ProductId: productId,
            Attributes: (attributes ?? []).Select(kv => new CartItemAttribute(kv.Key, kv.Value)).ToList(),
            Tags: tags ?? [],
            Price: price,
            Quantity: quantity
        );
}
