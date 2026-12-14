using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Persistence;
using OrderFlow.Messaging;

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
        PlaceOrderRequest request, OrdersDbContext db, IEventPublisher events, TimeProvider clock,
        CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var order = Order.Place(
            request.CustomerEmail,
            request.Lines.Select(l => new OrderLine(l.Sku, l.Quantity)),
            now);

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        // Known gap (the "dual write" problem): if the process dies or RabbitMQ is down between
        // the save above and this publish, the order exists but nobody hears about it.
        // M7 closes this with a transactional outbox.
        await events.PublishAsync(OrderIntegrationEvents.Placed(order, now), ct);

        return TypedResults.Created($"/orders/{order.Id}", OrderResponse.From(order));
    }

    static async Task<Results<Ok<OrderResponse>, NotFound>> GetOrder(
        Guid id, OrdersDbContext db, CancellationToken ct) =>
        await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct) is { } order
            ? TypedResults.Ok(OrderResponse.From(order))
            : TypedResults.NotFound();
}
