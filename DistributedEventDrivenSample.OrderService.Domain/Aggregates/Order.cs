using DistributedEventDrivenSample.SharedKernel;
using DistributedEventDrivenSample.OrderService.Domain.Events;

namespace DistributedEventDrivenSample.OrderService.Domain.Aggregates;

/// <summary>
/// Order aggregate root
/// </summary>
public class Order : Entity
{
    public string CustomerId { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public PaymentStatus PaymentStatus { get; private set; }
    
    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    // For EF Core
    private Order() { }

    public Order(string customerId, List<OrderItem> items)
    {
        CustomerId = customerId ?? throw new ArgumentNullException(nameof(customerId));
        _items = items ?? throw new ArgumentNullException(nameof(items));
        
        if (!_items.Any())
            throw new InvalidOperationException("Order must have at least one item");

        Status = OrderStatus.Pending;
        PaymentStatus = PaymentStatus.Pending;
        TotalAmount = CalculateTotalAmount();

        AddDomainEvent(new OrderCreatedDomainEvent(Id, CustomerId, TotalAmount, items));
    }

    public void MarkPaymentAsProcessing()
    {
        if (PaymentStatus != PaymentStatus.Pending)
            throw new InvalidOperationException($"Cannot process payment for order in {PaymentStatus} status");

        PaymentStatus = PaymentStatus.Processing;
        MarkAsUpdated();
    }

    public void ConfirmPayment()
    {
        // CRITICAL: Don't allow payment confirmation for cancelled orders
        if (Status == OrderStatus.Cancelled)
        {
            throw new InvalidOperationException("Cannot confirm payment for a cancelled order");
        }

        if (PaymentStatus == PaymentStatus.Completed)
            return; // Already confirmed, idempotent
            
        if (PaymentStatus != PaymentStatus.Processing && PaymentStatus != PaymentStatus.Pending)
            throw new InvalidOperationException($"Cannot confirm payment for order in {PaymentStatus} status");

        PaymentStatus = PaymentStatus.Completed;
        MarkAsUpdated();
        
        // Don't raise domain event here - saga already knows about it from integration event
    }

    public void FailPayment(string reason)
    {
        PaymentStatus = PaymentStatus.Failed;
        Status = OrderStatus.Cancelled;
        MarkAsUpdated();
        
        AddDomainEvent(new PaymentFailedDomainEvent(Id, reason));
    }

    public void Complete()
    {
        if (Status == OrderStatus.Cancelled)
            throw new InvalidOperationException("Cannot complete a cancelled order");

        if (PaymentStatus != PaymentStatus.Completed)
            throw new InvalidOperationException("Cannot complete order until payment is confirmed");

        Status = OrderStatus.Completed;
        MarkAsUpdated();
        
        AddDomainEvent(new OrderCompletedDomainEvent(Id, CustomerId));
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Completed)
            throw new InvalidOperationException("Cannot cancel a completed order");

        Status = OrderStatus.Cancelled;
        MarkAsUpdated();
        
        AddDomainEvent(new OrderCancelledDomainEvent(Id, "Order canceled"));
    }

    public void PaymentFailed(string reason)
    {
        if (Status == OrderStatus.Completed)
            throw new InvalidOperationException("Cannot fail payment for a completed order");

        Status = OrderStatus.Cancelled;
        PaymentStatus = PaymentStatus.Failed;
        
        MarkAsUpdated();

        AddDomainEvent(new OrderCancelledDomainEvent(Id, reason));
    }

    private decimal CalculateTotalAmount()
    {
        return _items.Sum(item => item.UnitPrice * item.Quantity);
    }
}

/// <summary>
/// Represents the status of an order
/// </summary>
public enum OrderStatus
{
    Pending,
    Completed,
    Cancelled
}

/// <summary>
/// Represents the payment status of an order
/// </summary>
public enum PaymentStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}
