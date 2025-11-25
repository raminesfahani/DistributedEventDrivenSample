using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.PaymentService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.PaymentService.Application.EventHandlers;

/// <summary>
/// Handles payment cancellation requests before payment completion.
/// Prevents payment processing for cancelled orders.
/// </summary>
public sealed class CancelPaymentEventHandler : IEventHandler<CancelPaymentIntegrationEvent>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IOutboxService _outboxService;
    private readonly ILogger<CancelPaymentEventHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CancelPaymentEventHandler"/> class.
    /// </summary>
    /// <param name="paymentRepository">The payment repository.</param>
    /// <param name="outboxService">The outbox service for reliable event publishing.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public CancelPaymentEventHandler(
        IPaymentRepository paymentRepository,
        IOutboxService outboxService,
        ILogger<CancelPaymentEventHandler> logger)
    {
        _paymentRepository = paymentRepository ?? throw new ArgumentNullException(nameof(paymentRepository));
        _outboxService = outboxService ?? throw new ArgumentNullException(nameof(outboxService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task HandleAsync(CancelPaymentIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        _logger.LogWarning(
            "Received payment cancellation request for Order {OrderId}. Reason: {Reason}",
            @event.OrderId,
            @event.Reason);

        try
        {
            var payment = await _paymentRepository.GetByOrderIdAsync(@event.OrderId, cancellationToken);

            if (payment == null)
            {
                _logger.LogInformation(
                    "No payment found for Order {OrderId}. Payment may not have been created yet",
                    @event.OrderId);
                return;
            }

            // Handle different payment states
            switch (payment.Status)
            {
                case Domain.Aggregates.PaymentStatus.Pending:
                case Domain.Aggregates.PaymentStatus.Processing:
                    // Cancel payment in progress
                    var previousStatus = payment.Status;
                    payment.Fail($"Order cancelled: {@event.Reason}");
                    await _paymentRepository.UpdateAsync(payment, cancellationToken);

                    // Publish payment failed event to notify Order Service
                    var failedEvent = new PaymentFailedIntegrationEvent(
                        payment.Id,
                        @event.OrderId,
                        $"Payment cancelled: {@event.Reason}");

                    await _outboxService.StoreEventAsync(failedEvent, cancellationToken);

                    _logger.LogInformation(
                        "Payment {PaymentId} for Order {OrderId} marked as failed due to order cancellation. Previous status: {PreviousStatus}",
                        payment.Id,
                        @event.OrderId,
                        previousStatus);
                    break;

                case Domain.Aggregates.PaymentStatus.Completed:
                    // Payment already completed - refund will be handled by CompensatePaymentEventHandler
                    _logger.LogWarning(
                        "Payment {PaymentId} for Order {OrderId} already completed. Cancellation request came too late. Refund process should be initiated",
                        payment.Id,
                        @event.OrderId);
                    break;

                case Domain.Aggregates.PaymentStatus.Failed:
                case Domain.Aggregates.PaymentStatus.Refunded:
                    // Already in terminal state, no action needed
                    _logger.LogInformation(
                        "Payment {PaymentId} for Order {OrderId} is already in {Status} status. No action required",
                        payment.Id,
                        @event.OrderId,
                        payment.Status);
                    break;

                default:
                    _logger.LogWarning(
                        "Payment {PaymentId} for Order {OrderId} is in unexpected status {Status}",
                        payment.Id,
                        @event.OrderId,
                        payment.Status);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing payment cancellation for Order {OrderId}. Reason: {Reason}",
                @event.OrderId,
                @event.Reason);
            throw;
        }
    }
}
