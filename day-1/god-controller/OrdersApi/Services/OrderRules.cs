// Services/OrderRules.cs
public static class OrderRules
{
    public const int MaxItems = 10;
    public const decimal MaxDiscountPercent = 50;
    public const decimal MaxUnitPrice = 100_000;
    public const int MaxPendingOrders = 5;
    public const string DefaultCurrency = "USD";
    public const decimal SaveCouponAmount = 5;
}