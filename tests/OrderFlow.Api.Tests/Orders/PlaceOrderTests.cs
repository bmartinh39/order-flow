using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using OrderFlow.Api.Orders;

namespace OrderFlow.Api.Tests.Orders;

// One app instance is shared by every test in this class (IClassFixture).
public class PlaceOrderTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task PlaceOrder_WithValidOrder_Returns201WithLocation()
    {
        var request = new PlaceOrderRequest("ada@example.com", [new OrderLineRequest("BOOK-001", 2)]);

        var response = await _client.PostAsJsonAsync("/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<Order>(TestJson.Options);
        Assert.NotNull(order);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(request.CustomerEmail, order.CustomerEmail);
        Assert.Equal(request.Lines, order.Lines);
        Assert.Equal($"/orders/{order.Id}", response.Headers.Location?.OriginalString);
    }

    // Raw JSON rather than PlaceOrderRequest, so a test can omit a field entirely.
    [Theory]
    [InlineData("""{ "lines": [{ "sku": "A", "quantity": 1 }] }""", "CustomerEmail")]
    [InlineData("""{ "customerEmail": "not-an-email", "lines": [{ "sku": "A", "quantity": 1 }] }""", "CustomerEmail")]
    [InlineData("""{ "customerEmail": "ada@example.com", "lines": [] }""", "Lines")]
    [InlineData("""{ "customerEmail": "ada@example.com", "lines": [{ "sku": "A", "quantity": 0 }] }""", "Lines[0].Quantity")]
    [InlineData("""{ "customerEmail": "ada@example.com", "lines": [{ "sku": "A", "quantity": 101 }] }""", "Lines[0].Quantity")]
    [InlineData("""{ "customerEmail": "ada@example.com", "lines": [{ "quantity": 1 }] }""", "Lines[0].Sku")]
    public async Task PlaceOrder_WithInvalidInput_Returns400NamingTheField(string json, string invalidField)
    {
        var response = await PostRawJson(json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains(invalidField, problem.Errors.Keys);
    }

    [Fact]
    public async Task PlaceOrder_WithMalformedJson_Returns400NotServerError()
    {
        var response = await PostRawJson("""{ "customerEmail": """);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PlaceOrder_StampsPlacedAtFromTimeProvider()
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
        // A derived factory with one service swapped; the shared fixture is untouched.
        var client = factory
            .WithWebHostBuilder(b => b.ConfigureTestServices(services =>
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(now))))
            .CreateClient();

        var response = await client.PostAsJsonAsync("/orders",
            new PlaceOrderRequest("ada@example.com", [new OrderLineRequest("BOOK-001", 1)]));

        var order = await response.Content.ReadFromJsonAsync<Order>(TestJson.Options);
        Assert.Equal(now, order!.PlacedAt);
    }

    private Task<HttpResponseMessage> PostRawJson(string json) =>
        _client.PostAsync("/orders", new StringContent(json, Encoding.UTF8, "application/json"));
}
