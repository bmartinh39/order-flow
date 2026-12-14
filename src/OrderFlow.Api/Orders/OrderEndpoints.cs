using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Persistence;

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

    static async Task<Created<OrderResponse>> PlaceOrder(
        PlaceOrderRequest request, OrdersDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var order = Order.Place(
            request.CustomerEmail,
            request.Lines.Select(l => new OrderLine(l.Sku, l.Quantity)),
            clock.GetUtcNow());

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/orders/{order.Id}", OrderResponse.From(order));
    }

    static async Task<Results<Ok<OrderResponse>, NotFound>> GetOrder(
        Guid id, OrdersDbContext db, CancellationToken ct) =>
        await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct) is { } order
            ? TypedResults.Ok(OrderResponse.From(order))
            : TypedResults.NotFound();
}
