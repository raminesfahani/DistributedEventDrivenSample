namespace DistributedEventDrivenSample.SharedKernel.IntegrationEvents;

/// <summary>
/// Integration events published by Payment Service and consumed by Order Service
/// </summary>
public record PaymentCompletedIntegrationEvent(
    Guid PaymentId,
    Guid OrderId,
    string CustomerId,
    decimal Amount,
    string TransactionId) : IntegrationEvent;

public record PaymentFailedIntegrationEvent(
    Guid PaymentId,
    Guid OrderId,
    string Reason) : IntegrationEvent;

public record PaymentRefundedIntegrationEvent(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount) : IntegrationEvent;

/// <summary>
/// Integration events published by Order Service and consumed by Payment Service
/// </summary>
public record PaymentRequestedIntegrationEvent(
    Guid OrderId,
    string CustomerId,
    decimal Amount) : IntegrationEvent;

public record CompensatePaymentIntegrationEvent(
    Guid OrderId,
    string Reason) : IntegrationEvent;

/// <summary>
/// Published when order is cancelled before payment completes
/// Used to prevent payment processing from continuing
/// </summary>
public record CancelPaymentIntegrationEvent(
    Guid OrderId,
    string Reason) : IntegrationEvent;
