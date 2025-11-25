using DistributedEventDrivenSample.OrderService.Domain.Aggregates;
using DistributedEventDrivenSample.SharedKernel;

namespace DistributedEventDrivenSample.OrderService.Domain.IntegrationEvents;

/// <summary>
/// Integration events for Order Service
/// Note: Payment-related events are in SharedKernel.IntegrationEvents
/// </summary>
public record OrderCreatedIntegrationEvent(
    Guid OrderId,
    string CustomerId,
    decimal TotalAmount,
    List<OrderItemDto> Items) : IntegrationEvent;

public record OrderCompletedIntegrationEvent(
    Guid OrderId,
    string CustomerId,
    decimal TotalAmount) : IntegrationEvent;

public record OrderCancelledIntegrationEvent(
    Guid OrderId,
    string Reason) : IntegrationEvent;

// DTOs
public record OrderItemDto(string ProductId, string ProductName, int Quantity, decimal UnitPrice);
