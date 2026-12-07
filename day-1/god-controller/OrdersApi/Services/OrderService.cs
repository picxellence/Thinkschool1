// Services/OrderService.cs
public enum OrderError { None, Validation, CustomerNotFound, TooManyPending }

public sealed record CreateOrderResult(OrderResponse? Order, OrderError Error, Dictionary<string, string[]>? Errors = null);

public interface IOrderService
{
    Task<CreateOrderResult> CreateAsync(CreateOrderRequest request, CancellationToken ct);
}

public sealed class OrderService(IOrderRepository repo, ILogger<OrderService> logger) : IOrderService
{
    public async Task<CreateOrderResult> CreateAsync(CreateOrderRequest r, CancellationToken ct)
    {
        var errors = OrderRequestValidator.Validate(r);
        if (errors.Count > 0) return new(null, OrderError.Validation, errors);

        var customer = await repo.GetCustomerAsync(r.CustomerId, ct);
        if (customer is null)
        {
            logger.LogWarning("Order rejected: customer {CustomerId} not found", r.CustomerId);
            return new(null, OrderError.CustomerNotFound);
        }
        if (!customer.IsActive)
            return new(null, OrderError.Validation,
                new() { ["customerId"] = ["The customer account is inactive."] });

        var pending = await repo.CountPendingAsync(customer.Id, ct);
        if (pending >= OrderRules.MaxPendingOrders)
        {
            logger.LogWarning("Order rejected: customer {CustomerId} has {Pending} pending orders", customer.Id, pending);
            return new(null, OrderError.TooManyPending);
        }

        var order = Build(r, customer);
        await repo.AddAsync(order, ct);
        logger.LogInformation("Created order {OrderId} for customer {CustomerId}, total {Total}", order.Id, customer.Id, order.Total);
        return new(ToResponse(order), OrderError.None);
    }

    private static decimal Round(decimal v) => decimal.Round(v, 2, MidpointRounding.AwayFromZero);

    private static Order Build(CreateOrderRequest r, Customer customer)
    {
        var now = DateTime.UtcNow;
        var a = r.ShippingAddress!;
        var items = r.Items!.Select((x, i) =>
        {
            var price = Round(x.UnitPrice);
            return new OrderItem
            {
                Sku = x.Sku.Trim().ToUpperInvariant(), Name = x.Name.Trim(), Quantity = x.Quantity,
                UnitPrice = price, LineTotal = Round(x.Quantity * price),
                AvailableQuantityAtOrder = x.AvailableQuantity, LineNumber = i + 1, AddedAt = now
            };
        }).ToList();

        var subtotal = items.Sum(i => i.LineTotal);
        var discount = Round(subtotal * r.DiscountPercent / 100m);
        var taxable = subtotal - discount;
        var tax = Round(taxable * r.TaxRate);
        var shipping = r.ShippingAmount;
        var couponDiscount = 0m;

        var coupon = r.CouponCode?.Trim().ToUpperInvariant();
        if (coupon is not null)
        {
            if (coupon.StartsWith("SAVE", StringComparison.Ordinal)) couponDiscount = OrderRules.SaveCouponAmount;
            if (coupon == "FREESHIP") shipping = 0;
        }

        return new Order
        {
            CustomerId = customer.Id, CreatedAt = now, UpdatedAt = now, Status = OrderStatus.Pending,
            Currency = string.IsNullOrWhiteSpace(r.Currency) ? OrderRules.DefaultCurrency : r.Currency.Trim().ToUpperInvariant(),
            ShippingAddressLine1 = a.Line1.Trim(), ShippingAddressLine2 = a.Line2?.Trim(),
            ShippingCity = a.City.Trim(), ShippingRegion = a.Region?.Trim(),
            ShippingPostalCode = a.PostalCode.Trim(), ShippingCountry = a.Country?.Trim(),
            CustomerEmailAtPurchase = customer.Email.Trim().ToLowerInvariant(),
            CustomerNameAtPurchase = customer.Name.Trim(), CustomerNote = r.CustomerNote?.Trim(),
            Subtotal = subtotal, DiscountPercent = r.DiscountPercent, DiscountAmount = discount,
            TaxRate = r.TaxRate, TaxAmount = tax, ShippingAmount = shipping,
            Total = Round(Math.Max(0, taxable + tax + shipping - couponDiscount)),
            CouponCode = coupon, PaymentMethod = r.PaymentMethod?.Trim().ToUpperInvariant(),
            ExternalReference = r.ExternalReference?.Trim(), LastUpdatedBy = "api", Items = items
        };
    }

    private static OrderResponse ToResponse(Order o) => new(
        o.Id, o.CustomerId, o.Status.ToString(), o.CreatedAt, o.Currency,
        o.Subtotal, o.DiscountAmount, o.TaxAmount, o.ShippingAmount, o.Total,
        o.Items.Select(i => new OrderItemResponse(i.Sku, i.Name, i.Quantity, i.UnitPrice, i.LineTotal, i.LineNumber)).ToList());
}