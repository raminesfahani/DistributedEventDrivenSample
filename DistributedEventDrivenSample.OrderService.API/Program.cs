using DistributedEventDrivenSample.Messaging;
using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.OrderService.API.Hubs;
using DistributedEventDrivenSample.OrderService.API.Services;
using DistributedEventDrivenSample.OrderService.Application.EventHandlers;
using DistributedEventDrivenSample.OrderService.Application.Sagas;
using DistributedEventDrivenSample.OrderService.Application.Services;
using DistributedEventDrivenSample.OrderService.Domain.IntegrationEvents;
using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.OrderService.Infrastructure.Persistence;
using DistributedEventDrivenSample.OrderService.Infrastructure.Persistence.Repositories;
using DistributedEventDrivenSample.ServiceDefaults;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations
builder.AddServiceDefaults();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Add SignalR
builder.Services.AddSignalR();

// Add CORS for SignalR
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://localhost:7xxx", "http://localhost:5xxx") // Update with actual Web URLs
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Add MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<OrderSaga>();
});

// Add DbContext
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("OrderDb") ??
        "Host=localhost;Database=orders;Username=postgres;Password=postgres"));

// Add repositories
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();

// Add notification service
builder.Services.AddScoped<IOrderNotificationService, OrderNotificationService>();

// Add messaging
builder.Services.AddMessaging();

// Register integration event handlers for events from Payment Service
builder.Services.AddEventHandler<PaymentCompletedIntegrationEvent, PaymentCompletedIntegrationEventHandler>();
builder.Services.AddEventHandler<PaymentFailedIntegrationEvent, PaymentFailedIntegrationEventHandler>();
builder.Services.AddEventHandler<PaymentRefundedIntegrationEvent, PaymentRefundedIntegrationEventHandler>();

// Register handlers for Order Service's own events (for external consumption)
builder.Services.AddEventHandler<OrderCompletedIntegrationEvent, OrderCompletedIntegrationEventHandler>();
builder.Services.AddEventHandler<OrderCancelledIntegrationEvent, OrderCancelledIntegrationEventHandler>();

// Add Kafka consumer to listen for payment events
builder.Services.AddKafkaConsumer(
    [
        "PaymentCompletedIntegrationEvent",
        "PaymentFailedIntegrationEvent",
        "PaymentRefundedIntegrationEvent",
        "OrderCompletedIntegrationEvent",
        "OrderCancelledIntegrationEvent"
    ],
    "order-service-group");

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Map SignalR hub
app.MapHub<OrderHub>("/hubs/orders");

app.MapDefaultEndpoints();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

app.Run();
