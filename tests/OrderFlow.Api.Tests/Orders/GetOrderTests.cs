using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using OrderFlow.Api.Orders;

namespace OrderFlow.Api.Tests.Orders;

public class GetOrderTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetOrder_AfterPlacing_ReturnsSameOrder()
    {
        var placed = await _client.PostAsJsonAsync("/orders",
            new PlaceOrderRequest("ada@example.com", [new OrderLineRequest("BOOK-001", 2)]));
        var created = await placed.Content.ReadFromJsonAsync<Order>(TestJson.Options);

        // Follow the Location header, as a real client would.
        var response = await _client.GetAsync(placed.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await response.Content.ReadFromJsonAsync<Order>(TestJson.Options);
        Assert.NotNull(fetched);
        Assert.Equal(created!.Id, fetched.Id);
        Assert.Equal(created.CustomerEmail, fetched.CustomerEmail);
        Assert.Equal(created.Status, fetched.Status);
        Assert.Equal(created.PlacedAt, fetched.PlacedAt);
        Assert.Equal(created.Lines, fetched.Lines);
    }

    [Fact]
    public async Task GetOrder_WithUnknownId_Returns404()
    {
        var response = await _client.GetAsync($"/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetOrder_WithNonGuidId_Returns404()
    {
        // The {id:guid} route constraint means no endpoint matches at all.
        var response = await _client.GetAsync("/orders/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
