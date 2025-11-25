using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.OrderService.Domain.Events;
using DistributedEventDrivenSample.OrderService.Domain.IntegrationEvents;
using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.Sagas;

/// <summary>
/// Saga orchestrator for managing order workflow with Payment Service
/// Implements compensation transactions for distributed transaction management
/// </summary>
public class OrderSaga :
    INotificationHandler<OrderCreatedDomainEvent>,
    INotificationHandler<PaymentCompletedDomainEvent>,
    INotificationHandler<PaymentFailedDomainEvent>,
    INotificationHandler<OrderCancelledDomainEvent>
{
    private readonly IOutboxService _outboxService;
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<OrderSaga> _logger;

    public OrderSaga(
        IOutboxService outboxService,
        IOrderRepository orderRepository,
        ILogger<OrderSaga> logger)
    {
        _outboxService = outboxService ?? throw new ArgumentNullException(nameof(outboxService));
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Step 1: Order created -> Request payment
    /// </summary>
    public async Task Handle(OrderCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        _logger.LogInformation("Order saga started for order {OrderId}", notification.OrderId);

        try
        {
            // Publish integration event for payment processing
            var paymentEvent = new PaymentRequestedIntegrationEvent(
                notification.OrderId,
                notification.CustomerId,
                notification.TotalAmount);

            await _outboxService.StoreEventAsync(paymentEvent, cancellationToken);

            _logger.LogInformation(
                "Payment requested for order {OrderId}, amount {Amount:C}",
                notification.OrderId,
                notification.TotalAmount);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error requesting payment for order {OrderId}",
                notification.OrderId);
            throw;
        }
    }

    /// <summary>
    /// Step 2: Payment completed -> Complete order
    /// </summary>
    public async Task Handle(PaymentCompletedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        _logger.LogInformation("Payment completed for order {OrderId}", notification.OrderId);

        try
        {
            var order = await _orderRepository.GetByIdAsync(notification.OrderId, cancellationToken);
            
            if (order == null)
            {
                _logger.LogWarning(
                    "Order {OrderId} not found when processing payment completion",
                    notification.OrderId);
                return;
            }

            // First confirm payment
            order.ConfirmPayment();
            
            // Then complete the order
            order.Complete();
            
            await _orderRepository.UpdateAsync(order, cancellationToken);

            var completedEvent = new OrderCompletedIntegrationEvent(
                order.Id,
                order.CustomerId,
                order.TotalAmount);

            await _outboxService.StoreEventAsync(completedEvent, cancellationToken);

            _logger.LogInformation("Order {OrderId} completed successfully", notification.OrderId);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(
                ex,
                "Cannot complete order {OrderId} - may be in invalid state",
                notification.OrderId);
            // Don't rethrow - order might have been cancelled
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error completing order {OrderId}",
                notification.OrderId);
            throw;
        }
    }

    /// <summary>
    /// Step 3a: Payment failed -> Cancel order (No compensation needed)
    /// </summary>
    public async Task Handle(PaymentFailedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        _logger.LogWarning(
            "Payment failed for order {OrderId}. Reason: {Reason}",
            notification.OrderId,
            notification.Reason);

        try
        {
            var order = await _orderRepository.GetByIdAsync(notification.OrderId, cancellationToken);
            
            if (order == null)
            {
                _logger.LogWarning(
                    "Order {OrderId} not found when processing payment failure",
                    notification.OrderId);
                return;
            }

            order.PaymentFailed(notification.Reason);
            await _orderRepository.UpdateAsync(order, cancellationToken);

            var cancelEvent = new OrderCancelledIntegrationEvent(
                notification.OrderId,
                $"Payment failed: {notification.Reason}");

            await _outboxService.StoreEventAsync(cancelEvent, cancellationToken);

            _logger.LogInformation("Order {OrderId} cancelled due to payment failure", notification.OrderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error cancelling order {OrderId} after payment failure",
                notification.OrderId);
            throw;
        }
    }

    /// <summary>
    /// Step 3b: Order cancelled (manual cancellation) -> Trigger compensation (refund payment if completed)
    /// This is the compensating transaction for the saga
    /// </summary>
    public async Task Handle(OrderCancelledDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        _logger.LogWarning("Order {OrderId} was cancelled, reason: {Reason}", notification.OrderId, notification.Reason);

        try
        {
            var order = await _orderRepository.GetByIdAsync(notification.OrderId, cancellationToken);
            
            if (order == null)
            {
                _logger.LogWarning(
                    "Order {OrderId} not found when processing cancellation",
                    notification.OrderId);
                return;
            }

            if (order.PaymentStatus == Domain.Aggregates.PaymentStatus.Completed)
            {
                _logger.LogInformation(
                    "Order {OrderId} had completed payment, triggering compensation (refund)",
                    notification.OrderId);

                // Trigger compensating transaction - refund the payment
                var compensateEvent = new CompensatePaymentIntegrationEvent(
                    notification.OrderId,
                    notification.Reason ?? "Order cancelled by user");

                await _outboxService.StoreEventAsync(compensateEvent, cancellationToken);

                _logger.LogInformation(
                    "Compensation requested for order {OrderId} - payment refund initiated",
                    notification.OrderId);
            }
            else
            {
                _logger.LogInformation(
                    "Order {OrderId} cancelled with payment status {PaymentStatus} - no refund needed",
                    notification.OrderId,
                    order.PaymentStatus);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing cancellation compensation for order {OrderId}",
                notification.OrderId);
            throw;
        }
    }
}
