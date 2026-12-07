public sealed class Order
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public OrderStatus Status { get; set; }

    public string Currency { get; set; } = "USD";

    public string ShippingAddressLine1 { get; set; } = "";

    public string? ShippingAddressLine2 { get; set; }

    public string ShippingCity { get; set; } = "";

    public string? ShippingRegion { get; set; }

    public string ShippingPostalCode { get; set; } = "";

    public string? ShippingCountry { get; set; }

    public string CustomerEmailAtPurchase { get; set; } = "";

    public string CustomerNameAtPurchase { get; set; } = "";

    public string? CustomerNote { get; set; }

    public decimal Subtotal { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxRate { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingAmount { get; set; }

    public decimal Total { get; set; }

    public string? CouponCode { get; set; }

    public string? PaymentMethod { get; set; }

    public string? ExternalReference { get; set; }

    public string? ClientIpAddress { get; set; }

    public string? UserAgent { get; set; }

    public string? RequestPath { get; set; }

    public string? LastUpdatedBy { get; set; }

    public bool IsArchived { get; set; }

    public bool IsPaid { get; set; }

    public bool IsCancelled { get; set; }

    public ICollection<OrderItem> Items { get; set; } =
        new List<OrderItem>();
}