// Contracts/OrderContracts.cs
public sealed record CreateOrderRequest(
    int CustomerId, List<OrderLineRequest>? Items, ShippingAddressRequest? ShippingAddress,
    decimal DiscountPercent, decimal TaxRate, decimal ShippingAmount, string? Currency,
    string? CouponCode, string? PaymentMethod, string? ExternalReference, string? CustomerNote);

public sealed record OrderLineRequest(string Sku, string Name, int Quantity, int AvailableQuantity, decimal UnitPrice);

public sealed record ShippingAddressRequest(
    string Line1, string? Line2, string City, string? Region, string PostalCode, string? Country);

public sealed record OrderItemResponse(string Sku, string Name, int Quantity, decimal UnitPrice, decimal LineTotal, int LineNumber);

public sealed record OrderResponse(
    int OrderId, int CustomerId, string Status, DateTime CreatedAt, string Currency,
    decimal Subtotal, decimal Discount, decimal Tax, decimal Shipping, decimal Total,
    IReadOnlyList<OrderItemResponse> Items);