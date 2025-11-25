using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.PaymentService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.PaymentService.Application.EventHandlers;

/// <summary>
/// Handles refund requests (compensating transaction) for the saga pattern.
/// </summary>
public sealed class CompensatePaymentEventHandler : IEventHandler<CompensatePaymentIntegrationEvent>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IOutboxService _outboxService;
    private readonly ILogger<CompensatePaymentEventHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompensatePaymentEventHandler"/> class.
    /// </summary>
    /// <param name="paymentRepository">The payment repository.</param>
    /// <param name="outboxService">The outbox service for reliable event publishing.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public CompensatePaymentEventHandler(
        IPaymentRepository paymentRepository,
        IOutboxService outboxService,
        ILogger<CompensatePaymentEventHandler> logger)
    {
        _paymentRepository = paymentRepository ?? throw new ArgumentNullException(nameof(paymentRepository));
        _outboxService = outboxService ?? throw new ArgumentNullException(nameof(outboxService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task HandleAsync(CompensatePaymentIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        _logger.LogWarning(
            "Processing refund for Order {OrderId}. Reason: {Reason}",
            @event.OrderId,
            @event.Reason);

        try
        {
            var payment = await _paymentRepository.GetByOrderIdAsync(@event.OrderId, cancellationToken);

            if (payment == null)
            {
                _logger.LogWarning(
                    "Payment not found for Order {OrderId}. No refund action required",
                    @event.OrderId);
                return;
            }

            if (payment.Status == Domain.Aggregates.PaymentStatus.Completed)
            {
                // Process refund for completed payment
                payment.Refund();
                await _paymentRepository.UpdateAsync(payment, cancellationToken);

                // Publish refund event via outbox for reliability
                var refundEvent = new PaymentRefundedIntegrationEvent(
                    payment.Id,
                    @event.OrderId,
                    payment.Amount);

                await _outboxService.StoreEventAsync(refundEvent, cancellationToken);

                _logger.LogInformation(
                    "Payment {PaymentId} refunded successfully for Order {OrderId}. Amount: {Amount:C}",
                    payment.Id,
                    @event.OrderId,
                    payment.Amount);
            }
            else
            {
                _logger.LogInformation(
                    "Payment {PaymentId} for Order {OrderId} is in {Status} status. No refund needed",
                    payment.Id,
                    @event.OrderId,
                    payment.Status);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing refund for Order {OrderId}. Reason: {Reason}",
                @event.OrderId,
                @event.Reason);
            throw;
        }
    }
}
