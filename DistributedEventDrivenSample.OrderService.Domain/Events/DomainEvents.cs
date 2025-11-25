using DistributedEventDrivenSample.OrderService.Domain.Aggregates;
using DistributedEventDrivenSample.SharedKernel;

namespace DistributedEventDrivenSample.OrderService.Domain.Events;

public record OrderCreatedDomainEvent(
    Guid OrderId,
    string CustomerId,
    decimal TotalAmount,
    List<OrderItem> Items) : DomainEvent;

public record PaymentCompletedDomainEvent(Guid OrderId) : DomainEvent;

public record PaymentFailedDomainEvent(Guid OrderId, string Reason) : DomainEvent;

public record OrderCompletedDomainEvent(Guid OrderId, string CustomerId) : DomainEvent;

public record OrderCancelledDomainEvent(Guid OrderId, string Reason) : DomainEvent;
