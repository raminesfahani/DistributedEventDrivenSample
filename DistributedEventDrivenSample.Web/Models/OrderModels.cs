namespace DistributedEventDrivenSample.Web.Models;

// DTOs for API responses
public record OrderDto(
    Guid Id,
    string CustomerId,
    string Status,
    decimal TotalAmount,
    string PaymentStatus,
    List<OrderItemDto> Items);

public record OrderItemDto(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice);

// Mutable classes for form binding
public class CreateOrderRequest
{
    public string CustomerId { get; set; } = string.Empty;
    public List<OrderItemRequest> Items { get; set; } = new();
}

public class OrderItemRequest
{
    public string ProductId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; } = 0;
}

public record CreateOrderResponse(Guid OrderId);

public record PaymentDto(
    Guid Id,
    Guid OrderId,
    string CustomerId,
    decimal Amount,
    string Status,
    string Method,
    string? TransactionId,
    string? FailureReason,
    DateTime? ProcessedAt);
