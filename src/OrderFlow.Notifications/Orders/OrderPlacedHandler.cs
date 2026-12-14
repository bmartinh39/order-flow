using OrderFlow.Contracts.Orders;
using OrderFlow.Messaging;

namespace OrderFlow.Notifications.Orders;

/// <summary>Sends the order confirmation. Simulated: a real email provider is out of scope.</summary>
public sealed class OrderPlacedHandler(ILogger<OrderPlacedHandler> logger) : IEventHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced @event, CancellationToken ct)
    {
        logger.LogInformation(
            "Order confirmation sent to {CustomerEmail} for order {OrderId} ({LineCount} lines)",
            @event.CustomerEmail, @event.OrderId, @event.Lines.Count);
        return Task.CompletedTask;
    }
}
