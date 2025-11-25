using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.OrderService.Domain.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.EventHandlers;

/// <summary>
/// Handles order completed events - can be used for external notifications, analytics, etc.
/// </summary>
public class OrderCompletedIntegrationEventHandler : IEventHandler<OrderCompletedIntegrationEvent>
{
    private readonly ILogger<OrderCompletedIntegrationEventHandler> _logger;

    public OrderCompletedIntegrationEventHandler(ILogger<OrderCompletedIntegrationEventHandler> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task HandleAsync(OrderCompletedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        _logger.LogInformation(
            "Order {OrderId} completed for customer {CustomerId} with total amount {Amount:C}",
            @event.OrderId,
            @event.CustomerId,
            @event.TotalAmount);

        try
        {
            // Future: Send notification to customer via email/SMS
            // Future: Update analytics/reporting dashboards
            // Future: Trigger fulfillment process
            // Future: Update inventory system
            // Future: Generate invoice

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing OrderCompletedIntegrationEvent for Order {OrderId}",
                @event.OrderId);
            // Don't throw - this is for external notifications only
        }
    }
}
