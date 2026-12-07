// Services/OrderRequestValidator.cs
public static class OrderRequestValidator
{
    public static Dictionary<string, string[]> Validate(CreateOrderRequest r)
    {
        var e = new Dictionary<string, List<string>>();
        void Add(string key, string msg)
        {
            if (!e.TryGetValue(key, out var list)) e[key] = list = [];
            list.Add(msg);
        }

        if (r.CustomerId <= 0) Add("customerId", "Must be greater than zero.");
        if (r.Items is null || r.Items.Count == 0) Add("items", "At least one item is required.");
        else if (r.Items.Count > OrderRules.MaxItems) Add("items", $"An order cannot contain more than {OrderRules.MaxItems} items.");

        if (r.ShippingAddress is null) Add("shippingAddress", "Required.");
        else
        {
            if (string.IsNullOrWhiteSpace(r.ShippingAddress.Line1)) Add("shippingAddress.line1", "Required.");
            if (string.IsNullOrWhiteSpace(r.ShippingAddress.City)) Add("shippingAddress.city", "Required.");
            if (string.IsNullOrWhiteSpace(r.ShippingAddress.PostalCode)) Add("shippingAddress.postalCode", "Required.");
        }

        if (r.DiscountPercent is < 0 or > OrderRules.MaxDiscountPercent)
            Add("discountPercent", $"Must be between 0 and {OrderRules.MaxDiscountPercent}.");
        if (r.TaxRate is < 0 or > 1) Add("taxRate", "Must be between 0 and 1.");
        if (r.ShippingAmount < 0) Add("shippingAmount", "Cannot be negative.");

        var currency = string.IsNullOrWhiteSpace(r.Currency) ? OrderRules.DefaultCurrency : r.Currency.Trim();
        if (currency.Length != 3) Add("currency", "Must be a three-letter code.");

        for (var i = 0; i < (r.Items?.Count ?? 0); i++)
        {
            var item = r.Items![i];
            var p = $"items[{i}]";
            if (item.Quantity <= 0) Add($"{p}.quantity", "Must be greater than zero.");
            if (item.Quantity > item.AvailableQuantity) Add($"{p}.quantity", "Exceeds available stock.");
            if (item.UnitPrice < 0 || item.UnitPrice > OrderRules.MaxUnitPrice) Add($"{p}.unitPrice", $"Must be between 0 and {OrderRules.MaxUnitPrice}.");
            if (string.IsNullOrWhiteSpace(item.Sku)) Add($"{p}.sku", "Required.");
            if (string.IsNullOrWhiteSpace(item.Name)) Add($"{p}.name", "Required.");
        }

        return e.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray());
    }
}