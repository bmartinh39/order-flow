using OrderFlow.Contracts;
using RabbitMQ.Client;

namespace OrderFlow.Messaging;

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct) where TEvent : IIntegrationEvent;
}

/// <summary>
/// Publishes integration events to the events exchange. Uses publisher confirms: a publish
/// only completes once the broker has taken responsibility for the message, and throws if it
/// refuses. Without confirms, a publish "succeeds" as soon as bytes leave the socket.
/// </summary>
public sealed class RabbitMqEventPublisher(RabbitMqConnection connection) : IEventPublisher, IAsyncDisposable
{
    // One channel, used by one publish at a time: channels must not be used concurrently.
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IChannel? _channel;

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct) where TEvent : IIntegrationEvent
    {
        var properties = new BasicProperties
        {
            MessageId = @event.MessageId.ToString(),
            CorrelationId = @event.CorrelationId.ToString(),
            Type = typeof(TEvent).Name,
            ContentType = MessageSerializer.ContentType,
            DeliveryMode = DeliveryModes.Persistent, // survives a broker restart (on durable queues)
            Timestamp = new AmqpTimestamp(@event.OccurredAt.ToUnixTimeSeconds()),
        };
        var body = MessageSerializer.Serialize(@event);

        await _lock.WaitAsync(ct);
        try
        {
            var channel = await GetChannelAsync(ct);
            await channel.BasicPublishAsync(Topology.EventsExchange, TEvent.RoutingKey,
                mandatory: false, properties, body, ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken ct)
    {
        if (_channel is { IsOpen: true }) return _channel;

        var conn = await connection.GetAsync(ct);
        _channel = await conn.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            ct);
        await Topology.DeclareEventsExchangeAsync(_channel, ct);
        return _channel;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        _lock.Dispose();
    }
}
