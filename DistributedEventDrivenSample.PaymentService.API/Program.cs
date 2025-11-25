using DistributedEventDrivenSample.Messaging;
using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.PaymentService.Application.EventHandlers;
using DistributedEventDrivenSample.PaymentService.Domain.Repositories;
using DistributedEventDrivenSample.PaymentService.Infrastructure.Persistence;
using DistributedEventDrivenSample.PaymentService.Infrastructure.Persistence.Repositories;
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

// Add MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<PaymentRequestedEventHandler>();
});

// Add DbContext
builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("PaymentDb") ?? 
        "Host=localhost;Database=payments;Username=postgres;Password=postgres"));

// Add repositories
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();

// Add messaging
builder.Services.AddMessaging();

// Register event handlers with the registry
builder.Services.AddEventHandler<PaymentRequestedIntegrationEvent, PaymentRequestedEventHandler>();
builder.Services.AddEventHandler<CompensatePaymentIntegrationEvent, CompensatePaymentEventHandler>();
builder.Services.AddEventHandler<CancelPaymentIntegrationEvent, CancelPaymentEventHandler>();

// Add Kafka consumer
builder.Services.AddKafkaConsumer(
    [
        "PaymentRequestedIntegrationEvent",
        "CompensatePaymentIntegrationEvent",
        "CancelPaymentIntegrationEvent"
    ],
    "payment-service-group");

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapDefaultEndpoints();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

app.Run();
