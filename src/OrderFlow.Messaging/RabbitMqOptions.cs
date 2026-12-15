using RabbitMQ.Client;

namespace OrderFlow.Messaging;

public sealed class RabbitMqOptions
{
    /// <summary>AMQP URI, e.g. <c>amqp://user:pass@localhost:5672/</c>. From <c>ConnectionStrings:RabbitMq</c>.</summary>
    public Uri? ConnectionUri { get; set; }

    /// <summary>
    /// How often each side proves it is alive; a silent client gets disconnected after a few missed ones.
    /// The lower of this and the broker's own value wins. From <c>RabbitMq:Heartbeat</c>; raised only for
    /// debugging, because a breakpoint freezes the client.
    /// </summary>
    public TimeSpan Heartbeat { get; set; } = ConnectionFactory.DefaultHeartbeat;

    /// <summary>Shown in the RabbitMQ management UI, so you can tell which service a connection belongs to.</summary>
    public string ClientName { get; set; } = AppDomain.CurrentDomain.FriendlyName;
}
