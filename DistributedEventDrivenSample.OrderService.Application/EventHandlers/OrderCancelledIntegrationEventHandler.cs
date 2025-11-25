using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.OrderService.Domain.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.EventHandlers;

/// <summary>
/// Handles order cancelled events - can be used for external notifications, cleanup, etc.
/// </summary>
public class OrderCancelledIntegrationEventHandler : IEventHandler<OrderCancelledIntegrationEvent>
{
    private readonly ILogger<OrderCancelledIntegrationEventHandler> _logger;

    public OrderCancelledIntegrationEventHandler(ILogger<OrderCancelledIntegrationEventHandler> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task HandleAsync(OrderCancelledIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        _logger.LogWarning(
            "Order {OrderId} cancelled. Reason: {Reason}",
            @event.OrderId,
            @event.Reason);

        try
        {
            // Future: Send cancellation notification to customer via email/SMS
            // Future: Release reserved inventory
            // Future: Update analytics/reporting dashboards
            // Future: Cancel any scheduled shipments
            // Future: Update CRM system

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing OrderCancelledIntegrationEvent for Order {OrderId}",
                @event.OrderId);
            // Don't throw - this is for external notifications only
        }
    }
}
