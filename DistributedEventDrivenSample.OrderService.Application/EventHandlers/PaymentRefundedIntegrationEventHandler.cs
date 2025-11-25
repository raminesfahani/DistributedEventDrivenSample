using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.OrderService.Application.Services;
using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.EventHandlers;

/// <summary>
/// Handles payment refunded events from Payment Service
/// </summary>
public class PaymentRefundedIntegrationEventHandler : IEventHandler<PaymentRefundedIntegrationEvent>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderNotificationService _notificationService;
    private readonly ILogger<PaymentRefundedIntegrationEventHandler> _logger;

    public PaymentRefundedIntegrationEventHandler(
        IOrderRepository orderRepository,
        IOrderNotificationService notificationService,
        ILogger<PaymentRefundedIntegrationEventHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task HandleAsync(PaymentRefundedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        _logger.LogInformation(
            "Payment refunded for Order {OrderId}, Payment {PaymentId}, Amount {Amount:C}",
            @event.OrderId,
            @event.PaymentId,
            @event.Amount);

        try
        {
            // Send SignalR notification about payment refund
            await _notificationService.NotifyPaymentStatusChanged(@event.OrderId, "Refunded");

            // Get updated order and notify
            var order = await _orderRepository.GetByIdAsync(@event.OrderId, cancellationToken);
            if (order != null)
            {
                await _notificationService.NotifyOrderUpdated(@event.OrderId, order.Status.ToString(), "Refunded");
                await _notificationService.NotifyAllOrdersChanged();

                _logger.LogInformation(
                    "Successfully notified refund for Order {OrderId}, Status: {Status}",
                    @event.OrderId,
                    order.Status);
            }
            else
            {
                _logger.LogWarning(
                    "Order {OrderId} not found for refund notification",
                    @event.OrderId);
            }

            // Future: Notify customer about refund via email/SMS
            // Future: Update order with refund transaction information
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing PaymentRefundedIntegrationEvent for Order {OrderId}",
                @event.OrderId);
            throw;
        }
    }
}
