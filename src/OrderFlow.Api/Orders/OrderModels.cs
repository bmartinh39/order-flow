using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Api.Orders;

public record PlaceOrderRequest(
    [Required, EmailAddress] string CustomerEmail,
    [Required, MinLength(1)] List<OrderLineRequest> Lines
);

public record OrderLineRequest(
    [Required] string Sku,
    [Range(1, 100)] int Quantity
);

public enum OrderStatus { Placed, Paid, Cancelled }

public record Order(
    Guid Id, 
    string CustomerEmail, 
    IReadOnlyList<OrderLineRequest> Lines,
    OrderStatus Status, 
    DateTimeOffset PlacedAt
);