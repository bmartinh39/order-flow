using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Orders;
using OrderFlow.Api.Persistence;
using OrderFlow.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<OrdersDbContext>((sp, options) => options
    .UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("Orders")
        ?? throw new InvalidOperationException("Connection string 'Orders' is not configured."))
    .UseSnakeCaseNamingConvention());
builder.Services.AddRabbitMqMessaging();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex switch
    {
        // Bad input (e.g. malformed JSON) stays a 400 instead of becoming a 500.
        BadHttpRequestException bad => bad.StatusCode,
        // A business rule the request violated; the request was well-formed.
        DomainException => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError
    }
});
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Convenient locally and in tests. Production would apply migrations as a
    // separate deployment step (e.g. an EF migration bundle), not on app start.
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Database.MigrateAsync();
}

app.MapOrderEndpoints();

app.Run();
