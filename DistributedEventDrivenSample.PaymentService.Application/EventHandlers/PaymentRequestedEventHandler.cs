using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.PaymentService.Domain.Aggregates;
using DistributedEventDrivenSample.PaymentService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.PaymentService.Application.EventHandlers;

/// <summary>
/// Handles payment requests from Order Service and processes payments through the payment gateway.
/// </summary>
public sealed class PaymentRequestedEventHandler : IEventHandler<PaymentRequestedIntegrationEvent>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IOutboxService _outboxService;
    private readonly ILogger<PaymentRequestedEventHandler> _logger;
    private readonly Random _random = Random.Shared; // Use shared instance for better performance

    /// <summary>
    /// Initializes a new instance of the <see cref="PaymentRequestedEventHandler"/> class.
    /// </summary>
    /// <param name="paymentRepository">The payment repository.</param>
    /// <param name="outboxService">The outbox service for reliable event publishing.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public PaymentRequestedEventHandler(
        IPaymentRepository paymentRepository,
        IOutboxService outboxService,
        ILogger<PaymentRequestedEventHandler> logger)
    {
        _paymentRepository = paymentRepository ?? throw new ArgumentNullException(nameof(paymentRepository));
        _outboxService = outboxService ?? throw new ArgumentNullException(nameof(outboxService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task HandleAsync(PaymentRequestedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        _logger.LogInformation(
            "Processing payment request for Order {OrderId}. Customer: {CustomerId}, Amount: {Amount:C}",
            @event.OrderId,
            @event.CustomerId,
            @event.Amount);

        try
        {
            // Create payment record
            var payment = new Payment(
                @event.OrderId,
                @event.CustomerId,
                @event.Amount,
                PaymentMethod.CreditCard);

            await _paymentRepository.AddAsync(payment, cancellationToken);

            // Mark payment as processing
            payment.Process();
            await _paymentRepository.UpdateAsync(payment, cancellationToken);

            // Simulate payment processing (in production, integrate with actual payment gateway)
            var paymentSuccess = await SimulatePaymentProcessingAsync(@event.Amount, cancellationToken);

            if (paymentSuccess)
            {
                await HandleSuccessfulPaymentAsync(payment, @event, cancellationToken);
            }
            else
            {
                await HandleFailedPaymentAsync(payment, @event, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Critical error processing payment for Order {OrderId}. Amount: {Amount:C}",
                @event.OrderId,
                @event.Amount);
            throw;
        }
    }

    /// <summary>
    /// Handles successful payment processing.
    /// </summary>
    private async Task HandleSuccessfulPaymentAsync(
        Payment payment,
        PaymentRequestedIntegrationEvent @event,
        CancellationToken cancellationToken)
    {
        var transactionId = $"TXN-{Guid.NewGuid():N}";
        payment.Complete(transactionId);
        await _paymentRepository.UpdateAsync(payment, cancellationToken);

        // Publish success event via outbox for reliability
        var successEvent = new PaymentCompletedIntegrationEvent(
            payment.Id,
            @event.OrderId,
            @event.CustomerId,
            @event.Amount,
            transactionId);

        await _outboxService.StoreEventAsync(successEvent, cancellationToken);

        _logger.LogInformation(
            "Payment {PaymentId} completed successfully for Order {OrderId}. Transaction: {TransactionId}",
            payment.Id,
            @event.OrderId,
            transactionId);
    }

    /// <summary>
    /// Handles failed payment processing.
    /// </summary>
    private async Task HandleFailedPaymentAsync(
        Payment payment,
        PaymentRequestedIntegrationEvent @event,
        CancellationToken cancellationToken)
    {
        const string failureReason = "Insufficient funds or payment declined by gateway";
        payment.Fail(failureReason);
        await _paymentRepository.UpdateAsync(payment, cancellationToken);

        // Publish failure event via outbox for reliability
        var failureEvent = new PaymentFailedIntegrationEvent(
            payment.Id,
            @event.OrderId,
            failureReason);

        await _outboxService.StoreEventAsync(failureEvent, cancellationToken);

        _logger.LogWarning(
            "Payment {PaymentId} failed for Order {OrderId}. Reason: {Reason}",
            payment.Id,
            @event.OrderId,
            failureReason);
    }

    /// <summary>
    /// Simulates payment gateway processing.
    /// In production, this would integrate with actual payment providers (Stripe, PayPal, etc.).
    /// </summary>
    /// <param name="amount">The payment amount.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if payment succeeds, false otherwise.</returns>
    private async Task<bool> SimulatePaymentProcessingAsync(decimal amount, CancellationToken cancellationToken)
    {
        // Simulate payment gateway latency
        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);

        // Simulate 70% success rate (configurable in production)
        return _random.NextDouble() < 0.7;
    }
}
