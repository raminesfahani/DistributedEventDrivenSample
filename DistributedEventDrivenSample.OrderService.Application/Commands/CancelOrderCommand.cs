using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.OrderService.Application.Services;
using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.Commands;

/// <summary>
/// Command to cancel an order.
/// </summary>
/// <param name="OrderId">The order identifier.</param>
public record CancelOrderCommand(Guid OrderId) : IRequest<Result>;

/// <summary>
/// Handler for the <see cref="CancelOrderCommand"/>.
/// </summary>
public sealed class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, Result>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMediator _mediator;
    private readonly IOutboxService _outboxService;
    private readonly IOrderNotificationService _notificationService;
    private readonly ILogger<CancelOrderCommandHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CancelOrderCommandHandler"/> class.
    /// </summary>
    public CancelOrderCommandHandler(
        IOrderRepository orderRepository,
        IMediator mediator,
        IOutboxService outboxService,
        IOrderNotificationService notificationService,
        ILogger<CancelOrderCommandHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _outboxService = outboxService ?? throw new ArgumentNullException(nameof(outboxService));
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<Result> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);

            if (order == null)
            {
                return Result.Failure($"Order {request.OrderId} not found");
            }

            if (order.Status == Domain.Aggregates.OrderStatus.Cancelled)
            {
                return Result.Failure("Order is already cancelled");
            }

            if (order.Status == Domain.Aggregates.OrderStatus.Completed)
            {
                return Result.Failure("Cannot cancel a completed order");
            }

            // CRITICAL: Send event to cancel payment processing if it's still pending
            if (order.PaymentStatus == Domain.Aggregates.PaymentStatus.Pending ||
                order.PaymentStatus == Domain.Aggregates.PaymentStatus.Processing)
            {
                var cancelPaymentEvent = new CancelPaymentIntegrationEvent(
                    request.OrderId,
                    "Order cancelled by user before payment completion");
                
                await _outboxService.StoreEventAsync(cancelPaymentEvent, cancellationToken);
                
                _logger.LogInformation(
                    "Sent CancelPaymentIntegrationEvent for Order {OrderId} to stop payment processing",
                    request.OrderId);
            }

            // Cancel the order
            order.Cancel();
            await _orderRepository.UpdateAsync(order, cancellationToken);

            // Send SignalR notifications in parallel
            var notificationTasks = new[]
            {
                _notificationService.NotifyOrderCancelled(request.OrderId, "User requested cancellation"),
                _notificationService.NotifyOrderUpdated(request.OrderId, "Cancelled", order.PaymentStatus.ToString()),
                _notificationService.NotifyAllOrdersChanged()
            };
            await Task.WhenAll(notificationTasks);

            // Publish domain events in batch (including OrderCancelledDomainEvent which triggers saga)
            if (order.DomainEvents.Any())
            {
                var publishTasks = order.DomainEvents
                    .Select(domainEvent => _mediator.Publish(domainEvent, cancellationToken))
                    .ToList();

                await Task.WhenAll(publishTasks);
                order.ClearDomainEvents();
            }

            _logger.LogInformation("Order {OrderId} cancelled successfully", request.OrderId);

            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling order {OrderId}", request.OrderId);
            return Result.Failure($"Failed to cancel order: {ex.Message}");
        }
    }
}
