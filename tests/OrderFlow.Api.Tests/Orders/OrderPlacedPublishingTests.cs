using System.Net.Http.Json;
using System.Text.Json;
using OrderFlow.Api.Orders;
using OrderFlow.Contracts.Orders;
using OrderFlow.Messaging;
using RabbitMQ.Client;

namespace OrderFlow.Api.Tests.Orders;

[Collection(ApiCollection.Name)]
public class OrderPlacedPublishingTests(OrdersApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();
    private IConnection _connection = null!;
    private IChannel _channel = null!;
    private string _queue = null!;

    // Act as a subscriber: a temporary queue bound to OrderPlaced, created before the order is placed.
    public async Task InitializeAsync()
    {
        _connection = await new ConnectionFactory { Uri = new Uri(factory.RabbitMqConnectionString) }
            .CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();
        await Topology.DeclareEventsExchangeAsync(_channel, CancellationToken.None);
        _queue = (await _channel.QueueDeclareAsync()).QueueName; // server-named, exclusive, auto-delete
        await _channel.QueueBindAsync(_queue, Topology.EventsExchange, OrderPlaced.RoutingKey);
    }

    [Fact]
    public async Task PlaceOrder_PublishesOrderPlaced()
    {
        var response = await _client.PostAsJsonAsync("/orders",
            new PlaceOrderRequest("ada@example.com", [new OrderLineRequest("BOOK-001", 2)]));
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>(TestJson.Options);

        var message = await WaitForMessageAsync(TimeSpan.FromSeconds(10));

        var @event = JsonSerializer.Deserialize<OrderPlaced>(message.Body.Span, TestJson.Options);
        Assert.NotNull(@event);
        Assert.Equal(order!.Id, @event.OrderId);
        Assert.Equal(order.Id, @event.CorrelationId);
        Assert.NotEqual(Guid.Empty, @event.MessageId);
        Assert.Equal("ada@example.com", @event.CustomerEmail);
        Assert.Equal([new OrderPlacedLine("BOOK-001", 2)], @event.Lines);

        var props = message.BasicProperties;
        Assert.Equal(@event.MessageId.ToString(), props.MessageId);
        Assert.Equal(@event.CorrelationId.ToString(), props.CorrelationId);
        Assert.Equal(nameof(OrderPlaced), props.Type);
        Assert.Equal("application/json", props.ContentType);
        Assert.Equal(DeliveryModes.Persistent, props.DeliveryMode);
    }

    private async Task<BasicGetResult> WaitForMessageAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (await _channel.BasicGetAsync(_queue, autoAck: true) is { } result) return result;
            await Task.Delay(50);
        }
        throw new TimeoutException($"No OrderPlaced message arrived within {timeout}.");
    }

    public async Task DisposeAsync()
    {
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
