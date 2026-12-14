namespace OrderFlow.Contracts.Orders;

/// <summary>Published by Orders when a customer has placed an order.</summary>
public sealed record OrderPlaced(
    Guid MessageId,
    Guid CorrelationId,
    DateTimeOffset OccurredAt,
    Guid OrderId,
    string CustomerEmail,
    IReadOnlyList<OrderPlacedLine> Lines
) : IIntegrationEvent
{
    public static string RoutingKey => "orders.order-placed";
}

public sealed record OrderPlacedLine(string Sku, int Quantity);
