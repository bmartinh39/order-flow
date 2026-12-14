using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace OrderFlow.Api.Tests;

/// <summary>
/// Runs the real API against throwaway PostgreSQL and RabbitMQ containers. Migrations are
/// applied by the app itself on startup (tests run in the Development environment).
/// </summary>
public sealed class OrdersApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-alpine").Build();

    public string RabbitMqConnectionString => _rabbitMq.GetConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Orders", _postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:RabbitMq", _rabbitMq.GetConnectionString());
    }

    public Task InitializeAsync() => Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());

    // Explicit, because WebApplicationFactory already has a DisposeAsync returning ValueTask.
    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _rabbitMq.DisposeAsync().AsTask());
    }
}

// Every test class in this collection shares one factory, so one set of containers.
// (xUnit runs tests within a collection sequentially.)
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<OrdersApiFactory>
{
    public const string Name = "Api";
}
