namespace OrderFlow.Api.Domain;

public enum OrderStatus { Placed, Paid, Cancelled }

/// <summary>
/// Aggregate root for an order. All state changes go through its methods, which
/// enforce the rules; nothing outside can set properties directly.
/// </summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    public Guid Id { get; private set; }
    public string CustomerEmail { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    // For EF Core, which materializes the object and then sets properties.
    private Order() { }

    public static Order Place(string customerEmail, IEnumerable<OrderLine> lines, DateTimeOffset placedAt)
    {
        if (string.IsNullOrWhiteSpace(customerEmail))
            throw new DomainException("An order needs a customer email.");

        var order = new Order
        {
            Id = Guid.CreateVersion7(placedAt),
            CustomerEmail = customerEmail.Trim(),
            Status = OrderStatus.Placed,
            PlacedAt = ToStoredPrecision(placedAt),
        };
        order._lines.AddRange(lines);

        if (order._lines.Count == 0)
            throw new DomainException("An order needs at least one line.");

        return order;
    }

    // UTC, truncated to whole microseconds: the precision PostgreSQL stores. Without this,
    // an order read back from the database would have a slightly different PlacedAt
    // than the one returned when it was created.
    private static DateTimeOffset ToStoredPrecision(DateTimeOffset time)
    {
        var utc = time.ToUniversalTime();
        return utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    public void MarkPaid()
    {
        if (Status != OrderStatus.Placed)
            throw new DomainException($"Only a placed order can be paid; this one is {Status}.");

        Status = OrderStatus.Paid;
    }

    // A paid order can still be cancelled, e.g. when stock turns out to be unavailable.
    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("The order is already cancelled.");

        Status = OrderStatus.Cancelled;
    }
}
