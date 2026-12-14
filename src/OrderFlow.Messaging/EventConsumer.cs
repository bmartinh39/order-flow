using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderFlow.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderFlow.Messaging;

/// <summary>Business logic for one event type. Resolved in a fresh DI scope per message.</summary>
public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent @event, CancellationToken ct);
}

/// <summary>
/// Owns one durable queue bound to <typeparamref name="TEvent"/>'s routing key and feeds
/// each delivery to <typeparamref name="THandler"/>. Acks manually, only after the handler
/// succeeds: if the process dies mid-handling, the broker redelivers the message.
/// </summary>
public sealed class EventConsumer<TEvent, THandler>(
    string queueName,
    RabbitMqConnection connection,
    IServiceScopeFactory scopes,
    ILogger<EventConsumer<TEvent, THandler>> logger) : IHostedService, IAsyncDisposable
    where TEvent : IIntegrationEvent
    where THandler : IEventHandler<TEvent>
{
    private readonly CancellationTokenSource _stopping = new();
    private IChannel? _channel;

    // Set up in StartAsync rather than a background loop, so the host only reports "started"
    // once the queue is bound and consuming, and fails fast if the broker is unreachable.
    public async Task StartAsync(CancellationToken ct)
    {
        var conn = await connection.GetAsync(ct);
        _channel = await conn.CreateChannelAsync(cancellationToken: ct);

        await Topology.DeclareEventsExchangeAsync(_channel, ct);
        await _channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: ct);
        await _channel.QueueBindAsync(queueName, Topology.EventsExchange, TEvent.RoutingKey, cancellationToken: ct);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnReceivedAsync;
        await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer, ct);

        logger.LogInformation("Consuming {Event} from queue {Queue}", typeof(TEvent).Name, queueName);
    }

    private async Task OnReceivedAsync(object sender, BasicDeliverEventArgs delivery)
    {
        var channel = ((AsyncEventingBasicConsumer)sender).Channel;
        using var _ = logger.BeginScope(new Dictionary<string, object?>
        {
            ["MessageId"] = delivery.BasicProperties.MessageId,
            ["CorrelationId"] = delivery.BasicProperties.CorrelationId,
        });

        try
        {
            var @event = MessageSerializer.Deserialize<TEvent>(delivery.Body);

            await using var scope = scopes.CreateAsyncScope();
            // The concrete handler, not "an IEventHandler<TEvent>": two queues in one service may
            // consume the same event with different handlers.
            var handler = scope.ServiceProvider.GetRequiredService<THandler>();
            await handler.HandleAsync(@event, _stopping.Token);

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
        {
            // Shutting down mid-message: put it back so another instance (or we, on restart) handles it.
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
        }
        catch (Exception ex)
        {
            // For now a failed message is dropped (logged). M4 adds retries and a dead-letter queue.
            logger.LogError(ex, "Failed to handle {Event}; message discarded", typeof(TEvent).Name);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        }
    }

    public async Task StopAsync(CancellationToken ct)
    {
        await _stopping.CancelAsync();
        if (_channel is { IsOpen: true }) await _channel.CloseAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        _stopping.Dispose();
    }
}
