using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace OrderFlow.Messaging;

/// <summary>
/// One long-lived TCP connection per service, shared by everything in it; channels are
/// the cheap, per-use part. Created lazily because opening a connection is async and
/// DI registration is not.
/// </summary>
public sealed class RabbitMqConnection(IOptions<RabbitMqOptions> options) : IAsyncDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;

    public async Task<IConnection> GetAsync(CancellationToken ct)
    {
        if (_connection is not null) return _connection;

        await _lock.WaitAsync(ct);
        try
        {
            if (_connection is not null) return _connection;

            var settings = options.Value;
            var factory = new ConnectionFactory
            {
                Uri = settings.ConnectionUri
                      ?? throw new InvalidOperationException("Connection string 'RabbitMq' is not configured."),
                ClientProvidedName = settings.ClientName,
                RequestedHeartbeat = settings.Heartbeat,
                // Reconnects and re-declares queues/bindings/consumers after a network blip.
                AutomaticRecoveryEnabled = true,
                TopologyRecoveryEnabled = true,
            };
            return _connection = await factory.CreateConnectionAsync(ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.DisposeAsync();
        _lock.Dispose();
    }
}
