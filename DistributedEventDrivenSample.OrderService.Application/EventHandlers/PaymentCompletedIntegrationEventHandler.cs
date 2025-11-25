using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.OrderService.Application.Services;
using DistributedEventDrivenSample.OrderService.Domain.Events;
using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.EventHandlers;

/// <summary>
/// Handles payment completed events from Payment Service
/// </summary>
public class PaymentCompletedIntegrationEventHandler : IEventHandler<PaymentCompletedIntegrationEvent>
{
    private readonly IMediator _mediator;
    private readonly IOrderRepository _orderRepository;
    private readonly IOutboxService _outboxService;
    private readonly IOrderNotificationService _notificationService;
    private readonly ILogger<PaymentCompletedIntegrationEventHandler> _logger;

    public PaymentCompletedIntegrationEventHandler(
        IMediator mediator,
        IOrderRepository orderRepository,
        IOutboxService outboxService,
        IOrderNotificationService notificationService,
        ILogger<PaymentCompletedIntegrationEventHandler> logger)
    {
        _mediator = mediator;
        _orderRepository = orderRepository;
        _outboxService = outboxService;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentCompletedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Received PaymentCompletedIntegrationEvent for Order {OrderId}, Payment {PaymentId}",
            @event.OrderId,
            @event.PaymentId);

        try
        {
            // CRITICAL: Check if order is already cancelled before processing payment
            var order = await _orderRepository.GetByIdAsync(@event.OrderId, cancellationToken);
            
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found, cannot process payment completion", @event.OrderId);
                return;
            }

            if (order.Status == Domain.Aggregates.OrderStatus.Cancelled)
            {
                _logger.LogWarning(
                    "Order {OrderId} is already cancelled, ignoring payment completion. Triggering compensation to refund payment.",
                    @event.OrderId);
                
                // Send SignalR notification
                await _notificationService.NotifyPaymentStatusChanged(@event.OrderId, "Completed");
                
                // CRITICAL: Trigger compensation to refund the payment since order was already cancelled
                var compensateEvent = new CompensatePaymentIntegrationEvent(
                    @event.OrderId,
                    "Payment completed for already cancelled order - automatic refund");

                await _outboxService.StoreEventAsync(compensateEvent, cancellationToken);
                
                _logger.LogInformation(
                    "Compensation event triggered for Order {OrderId} to refund Payment {PaymentId}",
                    @event.OrderId,
                    @event.PaymentId);
                
                return;
            }

            // Send SignalR notification about payment status change
            await _notificationService.NotifyPaymentStatusChanged(@event.OrderId, "Completed");

            // Raise domain event to trigger the saga
            var domainEvent = new PaymentCompletedDomainEvent(@event.OrderId);
            await _mediator.Publish(domainEvent, cancellationToken);

            // Get updated order and notify about completion
            order = await _orderRepository.GetByIdAsync(@event.OrderId, cancellationToken);
            if (order != null)
            {
                await _notificationService.NotifyOrderCompleted(@event.OrderId);
                await _notificationService.NotifyOrderUpdated(@event.OrderId, order.Status.ToString(), order.PaymentStatus.ToString());
                await _notificationService.NotifyAllOrdersChanged();
            }

            _logger.LogInformation(
                "Successfully processed PaymentCompletedIntegrationEvent for Order {OrderId}",
                @event.OrderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing PaymentCompletedIntegrationEvent for Order {OrderId}",
                @event.OrderId);
            throw;
        }
    }
}
