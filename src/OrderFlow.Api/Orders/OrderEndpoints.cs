using Microsoft.AspNetCore.Http.HttpResults;

namespace OrderFlow.Api.Orders;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders").WithTags("Orders");

        orders.MapPost("/", PlaceOrder);
        orders.MapGet("/{id:guid}", GetOrder);

        return app;
    }

    static Created<Order> PlaceOrder(PlaceOrderRequest request, IOrderStore store, TimeProvider clock)
    {
        var order = new Order(Guid.NewGuid(), request.CustomerEmail, request.Lines,
                              OrderStatus.Placed, clock.GetUtcNow());
        store.Add(order);
        return TypedResults.Created($"/orders/{order.Id}", order);
    }

    static Results<Ok<Order>, NotFound> GetOrder(Guid id, IOrderStore store) =>
        store.Find(id) is { } order
            ? TypedResults.Ok(order)
            : TypedResults.NotFound();
}