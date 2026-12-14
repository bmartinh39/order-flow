using OrderFlow.Api.Domain;
using OrderFlow.Contracts.Orders;

namespace OrderFlow.Api.Orders;

// Maps the internal model to the public event contract, so the domain can change
// without changing what other services receive.
internal static class OrderIntegrationEvents
{
    public static OrderPlaced Placed(Order order, DateTimeOffset now) => new(
        MessageId: Guid.CreateVersion7(now),
        CorrelationId: order.Id, // the order id ties together every message in this order's flow
        OccurredAt: now,
        OrderId: order.Id,
        CustomerEmail: order.CustomerEmail,
        Lines: [.. order.Lines.Select(l => new OrderPlacedLine(l.Sku, l.Quantity))]);
}
