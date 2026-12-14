using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Tests.Domain;

public class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static Order NewOrder() =>
        Order.Place("ada@example.com", [new OrderLine("BOOK-001", 2)], Now);

    [Fact]
    public void Place_CreatesPlacedOrder()
    {
        var order = Order.Place(" ada@example.com ", [new OrderLine("BOOK-001", 2)], Now);

        Assert.NotEqual(Guid.Empty, order.Id);
        Assert.Equal("ada@example.com", order.CustomerEmail);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(Now, order.PlacedAt);
        Assert.Equal([new OrderLine("BOOK-001", 2)], order.Lines);
    }

    [Fact]
    public void Place_StoresPlacedAtAsUtcMicroseconds()
    {
        var local = new DateTimeOffset(2026, 3, 1, 14, 0, 0, TimeSpan.FromHours(2)).AddTicks(1234567);

        var order = Order.Place("ada@example.com", [new OrderLine("A", 1)], local);

        Assert.Equal(TimeSpan.Zero, order.PlacedAt.Offset);
        Assert.Equal(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero).AddTicks(1234560), order.PlacedAt);
    }

    [Fact]
    public void Place_WithNoLines_Throws() =>
        Assert.Throws<DomainException>(() => Order.Place("ada@example.com", [], Now));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Place_WithoutEmail_Throws(string email) =>
        Assert.Throws<DomainException>(() => Order.Place(email, [new OrderLine("A", 1)], Now));

    [Fact]
    public void MarkPaid_WhenPlaced_SetsPaid()
    {
        var order = NewOrder();

        order.MarkPaid();

        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public void MarkPaid_WhenAlreadyPaid_Throws()
    {
        var order = NewOrder();
        order.MarkPaid();

        Assert.Throws<DomainException>(order.MarkPaid);
    }

    [Fact]
    public void MarkPaid_WhenCancelled_Throws()
    {
        var order = NewOrder();
        order.Cancel();

        Assert.Throws<DomainException>(order.MarkPaid);
    }

    [Fact]
    public void Cancel_WhenPaid_SetsCancelled()
    {
        var order = NewOrder();
        order.MarkPaid();

        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_Throws()
    {
        var order = NewOrder();
        order.Cancel();

        Assert.Throws<DomainException>(order.Cancel);
    }
}

public class OrderLineTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(OrderLine.MaxQuantity + 1)]
    public void New_WithQuantityOutOfRange_Throws(int quantity) =>
        Assert.Throws<DomainException>(() => new OrderLine("BOOK-001", quantity));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void New_WithoutSku_Throws(string sku) =>
        Assert.Throws<DomainException>(() => new OrderLine(sku, 1));

    [Fact]
    public void Lines_WithSameValues_AreEqual() =>
        Assert.Equal(new OrderLine("BOOK-001", 2), new OrderLine("BOOK-001", 2));
}
