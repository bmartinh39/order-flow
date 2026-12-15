using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderFlow.Contracts;

namespace OrderFlow.Messaging;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>Registers the shared RabbitMQ connection and the event publisher.</summary>
    public static IServiceCollection AddRabbitMqMessaging(this IServiceCollection services)
    {
        services.AddOptions<RabbitMqOptions>()
            .Configure<IConfiguration>((options, config) =>
            {
                if (config.GetConnectionString("RabbitMq") is { Length: > 0 } uri)
                    options.ConnectionUri = new Uri(uri);
                options.Heartbeat = config.GetValue("RabbitMq:Heartbeat", options.Heartbeat);
            })
            .Validate(o => o.ConnectionUri is not null, "Connection string 'RabbitMq' is not configured.")
            .ValidateOnStart();

        services.AddSingleton<RabbitMqConnection>();
        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        return services;
    }

    /// <summary>
    /// Consumes <typeparamref name="TEvent"/> from <paramref name="queueName"/> with
    /// <typeparamref name="THandler"/>. Name queues <c>&lt;consumer&gt;.&lt;event&gt;</c>,
    /// e.g. <c>notifications.order-placed</c>.
    /// </summary>
    public static IServiceCollection AddEventConsumer<TEvent, THandler>(this IServiceCollection services, string queueName)
        where TEvent : IIntegrationEvent
        where THandler : class, IEventHandler<TEvent>
    {
        services.TryAddScoped<THandler>();
        // Not AddHostedService: it de-duplicates by type, which would silently drop a second queue
        // registered with the same event and handler.
        services.AddSingleton<IHostedService>(sp => new EventConsumer<TEvent, THandler>(
            queueName,
            sp.GetRequiredService<RabbitMqConnection>(),
            sp.GetRequiredService<IServiceScopeFactory>(),
            sp.GetRequiredService<ILogger<EventConsumer<TEvent, THandler>>>()));
        return services;
    }
}
