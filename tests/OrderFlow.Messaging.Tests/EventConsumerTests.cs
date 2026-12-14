using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderFlow.Contracts;
using Testcontainers.RabbitMq;

namespace OrderFlow.Messaging.Tests;

public sealed class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container = new RabbitMqBuilder("rabbitmq:4-alpine").Build();
    public string ConnectionString => _container.GetConnectionString();
    public Task InitializeAsync() => _container.StartAsync();
    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

public sealed record TestEvent(Guid MessageId, Guid CorrelationId, DateTimeOffset OccurredAt, string Payload)
    : IIntegrationEvent
{
    public static string RoutingKey => "tests.test-event";

    public static TestEvent Create(string payload) =>
        new(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, payload);
}

/// <summary>Records what each queue received. Payload "fail" makes the handler throw.</summary>
public sealed class Inbox
{
    public ConcurrentQueue<(string Queue, TestEvent Event)> Received { get; } = new();

    public async Task WaitForAsync(Func<IReadOnlyCollection<(string Queue, TestEvent Event)>, bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition(Received))
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("Expected messages did not arrive.");
            await Task.Delay(50);
        }
    }
}

public abstract class RecordingHandler(Inbox inbox, string queue) : IEventHandler<TestEvent>
{
    public Task HandleAsync(TestEvent @event, CancellationToken ct)
    {
        if (@event.Payload == "fail") throw new InvalidOperationException("Simulated handler failure.");
        inbox.Received.Enqueue((queue, @event));
        return Task.CompletedTask;
    }
}

public sealed class QueueAHandler(Inbox inbox) : RecordingHandler(inbox, "a");
public sealed class QueueBHandler(Inbox inbox) : RecordingHandler(inbox, "b");

public class EventConsumerTests(RabbitMqFixture rabbitMq) : IClassFixture<RabbitMqFixture>, IAsyncLifetime
{
    private IHost _host = null!;
    private readonly Inbox _inbox = new();

    // Two consumers of the same event on different queues, like two services subscribing to OrderPlaced.
    public async Task InitializeAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:RabbitMq"] = rabbitMq.ConnectionString });
        builder.Services.AddSingleton(_inbox);
        builder.Services.AddRabbitMqMessaging();
        // Unique queue names per test, so leftovers from one test can't leak into another.
        var suffix = Guid.NewGuid().ToString("N")[..8];
        builder.Services.AddEventConsumer<TestEvent, QueueAHandler>($"tests.a-{suffix}");
        builder.Services.AddEventConsumer<TestEvent, QueueBHandler>($"tests.b-{suffix}");

        _host = builder.Build();
        await _host.StartAsync(); // returns once both queues are bound and consuming
    }

    private Task PublishAsync(TestEvent @event) =>
        _host.Services.GetRequiredService<IEventPublisher>().PublishAsync(@event, CancellationToken.None);

    [Fact]
    public async Task PublishedEvent_ReachesHandlerWithSameContent()
    {
        var sent = TestEvent.Create("hello");

        await PublishAsync(sent);

        await _inbox.WaitForAsync(r => r.Any(m => m.Queue == "a"));
        Assert.Equal(sent, _inbox.Received.First(m => m.Queue == "a").Event);
    }

    [Fact]
    public async Task EveryBoundQueue_GetsItsOwnCopy()
    {
        var sent = TestEvent.Create("fan-out");

        await PublishAsync(sent);

        await _inbox.WaitForAsync(r => r.Count == 2);
        Assert.Equal(["a", "b"], _inbox.Received.Select(m => m.Queue).Order());
        Assert.All(_inbox.Received, m => Assert.Equal(sent, m.Event));
    }

    [Fact]
    public async Task HandlerFailure_DoesNotStopTheConsumer()
    {
        await PublishAsync(TestEvent.Create("fail"));
        var next = TestEvent.Create("after-failure");
        await PublishAsync(next);

        await _inbox.WaitForAsync(r => r.Count(m => m.Queue == "a") == 1);
        Assert.Equal(next, _inbox.Received.Single(m => m.Queue == "a").Event);
    }

    public async Task DisposeAsync()
    {
        await _host.StopAsync();
        // Async on purpose: the synchronous Dispose() blocks on async RabbitMQ cleanup and
        // deadlocks against xUnit's synchronization context until a 45s timeout fires.
        await ((IAsyncDisposable)_host).DisposeAsync();
    }
}
