// OrderServiceTests.cs
using Microsoft.Extensions.Logging.Abstractions;

public class OrderServiceTests
{
    private sealed class FakeRepo(Customer? customer, int pending = 0) : IOrderRepository
    {
        public Task<Customer?> GetCustomerAsync(int id, CancellationToken ct) => Task.FromResult(customer);
        public Task<int> CountPendingAsync(int customerId, CancellationToken ct) => Task.FromResult(pending);
        public Task AddAsync(Order order, CancellationToken ct) { order.Id = 1; return Task.CompletedTask; }
    }

    private static Customer Ada() => new() { Id = 1, Name = "Ada", Email = "ada@example.com", IsActive = true };

    private static OrderService Service(Customer? c) => new(new FakeRepo(c), NullLogger<OrderService>.Instance);

    private static OrderLineRequest Line(int qty, int available) => new("a1", "Pen", qty, available, 3.5m);

    private static CreateOrderRequest Request(List<OrderLineRequest> items) =>
        new(1, items, new ShippingAddressRequest("1 Main", null, "Pune", null, "411001", null),
            0, 0, 0, null, null, null, null, null);

    [Fact]
    public async Task Rejects_quantity_above_available_stock()
    {
        var result = await Service(Ada()).CreateAsync(Request([Line(6, 5)]), CancellationToken.None);

        Assert.Equal(OrderError.Validation, result.Error);
        Assert.Contains("items[0].quantity", result.Errors!.Keys);
    }

    [Fact]
    public async Task Rejects_an_eleventh_item()
    {
        var items = Enumerable.Range(1, 11).Select(_ => Line(1, 5)).ToList();

        var result = await Service(Ada()).CreateAsync(Request(items), CancellationToken.None);

        Assert.Equal(OrderError.Validation, result.Error);
        Assert.Contains("items", result.Errors!.Keys);
    }

    [Fact]
    public async Task Missing_customer_returns_not_found_instead_of_throwing()
    {
        var result = await Service(null).CreateAsync(Request([Line(2, 5)]), CancellationToken.None);

        Assert.Equal(OrderError.CustomerNotFound, result.Error);
    }
}