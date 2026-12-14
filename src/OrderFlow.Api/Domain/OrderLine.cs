namespace OrderFlow.Api.Domain;

/// <summary>
/// Value object: one SKU and how many of it. Immutable, compared by value,
/// and impossible to construct in an invalid state.
/// </summary>
public sealed record OrderLine
{
    public const int MaxQuantity = 100;

    public string Sku { get; }
    public int Quantity { get; }

    public OrderLine(string sku, int quantity)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("An order line needs a SKU.");
        if (quantity is < 1 or > MaxQuantity)
            throw new DomainException($"Quantity must be between 1 and {MaxQuantity}, got {quantity}.");

        Sku = sku.Trim();
        Quantity = quantity;
    }
}
