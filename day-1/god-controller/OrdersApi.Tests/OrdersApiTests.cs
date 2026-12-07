// OrdersApiTests.cs
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

public class OrdersApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public OrdersApiTests(WebApplicationFactory<Program> factory)
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"orders-test-{Guid.NewGuid():N}.db");
        _client = factory.WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Orders", $"Data Source={dbPath}")).CreateClient();
    }

    [Fact]
    public async Task Post_with_unknown_customer_returns_404()
    {
        var body = new
        {
            customerId = 999,
            items = new[] { new { sku = "a1", name = "Pen", quantity = 2, availableQuantity = 5, unitPrice = 3.5 } },
            shippingAddress = new { line1 = "1 Main", city = "Pune", postalCode = "411001" }
        };

        var response = await _client.PostAsJsonAsync("/api/orders", body);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}