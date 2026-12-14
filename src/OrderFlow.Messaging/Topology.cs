using RabbitMQ.Client;

namespace OrderFlow.Messaging;

/// <summary>The broker objects every service agrees on.</summary>
public static class Topology
{
    /// <summary>
    /// One topic exchange for all integration events. Publishers only know this exchange
    /// and a routing key; which queues receive the message is up to the consumers' bindings.
    /// </summary>
    public const string EventsExchange = "orderflow.events";

    // Declaring is idempotent, so publishers and consumers can both do it safely
    // without caring which one starts first.
    public static Task DeclareEventsExchangeAsync(IChannel channel, CancellationToken ct) =>
        channel.ExchangeDeclareAsync(EventsExchange, ExchangeType.Topic, durable: true, autoDelete: false,
            cancellationToken: ct);
}
