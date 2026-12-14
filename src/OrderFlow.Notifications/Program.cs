using OrderFlow.Contracts.Orders;
using OrderFlow.Messaging;
using OrderFlow.Notifications.Orders;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddRabbitMqMessaging();
builder.Services.AddEventConsumer<OrderPlaced, OrderPlacedHandler>("notifications.order-placed");

builder.Build().Run();
