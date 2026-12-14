using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace OrderFlow.Api.Tests;

/// <summary>
/// Runs the real API against a throwaway PostgreSQL in Docker. Migrations are applied
/// by the app itself on startup (tests run in the Development environment).
/// </summary>
public sealed class OrdersApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Orders", _postgres.GetConnectionString());

    public Task InitializeAsync() => _postgres.StartAsync();

    // Explicit, because WebApplicationFactory already has a DisposeAsync returning ValueTask.
    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

// Every test class in this collection shares one factory, so one container.
// (xUnit runs tests within a collection sequentially.)
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<OrdersApiFactory>
{
    public const string Name = "Api";
}
