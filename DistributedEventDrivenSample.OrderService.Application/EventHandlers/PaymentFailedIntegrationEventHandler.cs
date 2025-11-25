using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.OrderService.Application.Services;
using DistributedEventDrivenSample.OrderService.Domain.Events;
using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.EventHandlers;

/// <summary>
/// Handles payment failed events from Payment Service
/// </summary>
public class PaymentFailedIntegrationEventHandler : IEventHandler<PaymentFailedIntegrationEvent>
{
    private readonly IMediator _mediator;
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderNotificationService _notificationService;
    private readonly ILogger<PaymentFailedIntegrationEventHandler> _logger;

    public PaymentFailedIntegrationEventHandler(
        IMediator mediator,
        IOrderRepository orderRepository,
        IOrderNotificationService notificationService,
        ILogger<PaymentFailedIntegrationEventHandler> logger)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task HandleAsync(PaymentFailedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        _logger.LogWarning(
            "Received PaymentFailedIntegrationEvent for Order {OrderId}, Payment {PaymentId}. Reason: {Reason}",
            @event.OrderId,
            @event.PaymentId,
            @event.Reason);

        try
        {
            // Verify order exists before processing
            var order = await _orderRepository.GetByIdAsync(@event.OrderId, cancellationToken);
            
            if (order == null)
            {
                _logger.LogWarning(
                    "Order {OrderId} not found, cannot process payment failure",
                    @event.OrderId);
                return;
            }

            // Send SignalR notification about payment failure
            await _notificationService.NotifyPaymentStatusChanged(@event.OrderId, "Failed");

            // Raise domain event to trigger the saga
            var domainEvent = new PaymentFailedDomainEvent(
                @event.OrderId,
                @event.Reason);
            await _mediator.Publish(domainEvent, cancellationToken);

            // Notify about order cancellation
            await _notificationService.NotifyOrderCancelled(@event.OrderId, $"Payment failed: {@event.Reason}");
            await _notificationService.NotifyOrderUpdated(@event.OrderId, order.Status.ToString(), order.PaymentStatus.ToString());
            await _notificationService.NotifyAllOrdersChanged();

            _logger.LogInformation(
                "Successfully processed PaymentFailedIntegrationEvent for Order {OrderId}",
                @event.OrderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing PaymentFailedIntegrationEvent for Order {OrderId}",
                @event.OrderId);
            throw;
        }
    }
}
