using DistributedEventDrivenSample.SharedKernel;
using DistributedEventDrivenSample.PaymentService.Domain.Events;

namespace DistributedEventDrivenSample.PaymentService.Domain.Aggregates;

/// <summary>
/// Payment aggregate root
/// </summary>
public class Payment : Entity
{
    public Guid OrderId { get; private set; }
    public string CustomerId { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public PaymentMethod Method { get; private set; }
    public string? TransactionId { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime? ProcessedAt { get; private set; }

    private Payment() { } // For EF Core

    public Payment(Guid orderId, string customerId, decimal amount, PaymentMethod method)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("Order ID cannot be empty", nameof(orderId));
        
        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentNullException(nameof(customerId));
        
        if (amount <= 0)
            throw new ArgumentException("Amount must be greater than zero", nameof(amount));

        OrderId = orderId;
        CustomerId = customerId;
        Amount = amount;
        Method = method;
        Status = PaymentStatus.Pending;

        AddDomainEvent(new PaymentCreatedDomainEvent(Id, OrderId, Amount));
    }

    public void Process()
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException($"Cannot process payment in {Status} status");

        Status = PaymentStatus.Processing;
        MarkAsUpdated();
        
        AddDomainEvent(new PaymentProcessingDomainEvent(Id, OrderId));
    }

    public void Complete(string transactionId)
    {
        if (Status != PaymentStatus.Processing)
            throw new InvalidOperationException($"Cannot complete payment in {Status} status");

        if (string.IsNullOrWhiteSpace(transactionId))
            throw new ArgumentNullException(nameof(transactionId));

        Status = PaymentStatus.Completed;
        TransactionId = transactionId;
        ProcessedAt = DateTime.UtcNow;
        MarkAsUpdated();
        
        AddDomainEvent(new PaymentCompletedDomainEvent(Id, OrderId, TransactionId));
    }

    public void Fail(string reason)
    {
        if (Status == PaymentStatus.Completed)
            throw new InvalidOperationException("Cannot fail a completed payment");

        Status = PaymentStatus.Failed;
        FailureReason = reason;
        ProcessedAt = DateTime.UtcNow;
        MarkAsUpdated();
        
        AddDomainEvent(new PaymentFailedDomainEvent(Id, OrderId, reason));
    }

    public void Refund()
    {
        if (Status != PaymentStatus.Completed)
            throw new InvalidOperationException("Can only refund completed payments");

        Status = PaymentStatus.Refunded;
        ProcessedAt = DateTime.UtcNow;
        MarkAsUpdated();
        
        AddDomainEvent(new PaymentRefundedDomainEvent(Id, OrderId, Amount));
    }
}

public enum PaymentStatus
{
    Pending,
    Processing,
    Completed,
    Failed,
    Refunded
}

public enum PaymentMethod
{
    CreditCard,
    DebitCard,
    PayPal,
    BankTransfer
}
