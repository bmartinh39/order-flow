namespace OrderFlow.Contracts;

/// <summary>
/// An event published on RabbitMQ for other services. This is a public contract:
/// change it only by adding members. A breaking change means a new event type.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>Unique per message; consumers use it to detect duplicates.</summary>
    Guid MessageId { get; }

    /// <summary>Ties together every message caused by the same business flow (here, one order).</summary>
    Guid CorrelationId { get; }

    DateTimeOffset OccurredAt { get; }

    /// <summary>Routing key on the <c>orderflow.events</c> exchange: <c>&lt;service&gt;.&lt;event&gt;</c>.</summary>
    static abstract string RoutingKey { get; }
}
