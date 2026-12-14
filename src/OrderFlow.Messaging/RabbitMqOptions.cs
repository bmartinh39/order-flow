namespace OrderFlow.Messaging;

public sealed class RabbitMqOptions
{
    /// <summary>AMQP URI, e.g. <c>amqp://user:pass@localhost:5672/</c>. From <c>ConnectionStrings:RabbitMq</c>.</summary>
    public Uri? ConnectionUri { get; set; }

    /// <summary>Shown in the RabbitMQ management UI, so you can tell which service a connection belongs to.</summary>
    public string ClientName { get; set; } = AppDomain.CurrentDomain.FriendlyName;
}
