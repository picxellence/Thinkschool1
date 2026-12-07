// Endpoints/OrderEndpoints.cs
using Microsoft.AspNetCore.Http.HttpResults;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orders", CreateOrder);
        return app;
    }

    private static async Task<Results<Created<OrderResponse>, ValidationProblem, NotFound, Conflict>> CreateOrder(
        CreateOrderRequest request, IOrderService service, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);

        if (result.Error == OrderError.Validation) return TypedResults.ValidationProblem(result.Errors!);
        if (result.Error == OrderError.CustomerNotFound) return TypedResults.NotFound();
        if (result.Error == OrderError.TooManyPending) return TypedResults.Conflict();

        return TypedResults.Created($"/api/orders/{result.Order!.OrderId}", result.Order);
    }
}