using System.ComponentModel.DataAnnotations;
using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Orders;

// API contract. Kept separate from the domain model so either can change
// without silently changing the other.

public record PlaceOrderRequest(
    [Required, EmailAddress, MaxLength(320)] string CustomerEmail,
    [Required, MinLength(1)] List<OrderLineRequest> Lines
);

public record OrderLineRequest(
    [Required, MaxLength(64)] string Sku,
    [Range(1, OrderLine.MaxQuantity)] int Quantity
);

public record OrderResponse(
    Guid Id,
    string CustomerEmail,
    IReadOnlyList<OrderLineResponse> Lines,
    OrderStatus Status,
    DateTimeOffset PlacedAt
)
{
    public static OrderResponse From(Order order) => new(
        order.Id,
        order.CustomerEmail,
        [.. order.Lines.Select(l => new OrderLineResponse(l.Sku, l.Quantity))],
        order.Status,
        order.PlacedAt);
}

public record OrderLineResponse(string Sku, int Quantity);
