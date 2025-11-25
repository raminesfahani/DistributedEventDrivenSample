using DistributedEventDrivenSample.OrderService.API.Hubs;
using DistributedEventDrivenSample.OrderService.Application.Services;
using Microsoft.AspNetCore.SignalR;

namespace DistributedEventDrivenSample.OrderService.API.Services;

/// <summary>
/// Service for sending real-time notifications via SignalR
/// </summary>
public class OrderNotificationService : IOrderNotificationService
{
    private readonly IHubContext<OrderHub> _hubContext;
    private readonly ILogger<OrderNotificationService> _logger;

    public OrderNotificationService(
        IHubContext<OrderHub> hubContext,
        ILogger<OrderNotificationService> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyOrderCreated(Guid orderId, string customerId, decimal totalAmount)
    {
        var notification = new
        {
            OrderId = orderId,
            CustomerId = customerId,
            TotalAmount = totalAmount,
            Status = "Pending",
            PaymentStatus = "Pending",
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.Clients.Group("all-orders")
            .SendAsync("OrderCreated", notification);

        await _hubContext.Clients.Group($"order-{orderId}")
            .SendAsync("OrderUpdated", notification);

        _logger.LogInformation("Notified clients: Order {OrderId} created", orderId);
    }

    public async Task NotifyOrderUpdated(Guid orderId, string status, string paymentStatus)
    {
        var notification = new
        {
            OrderId = orderId,
            Status = status,
            PaymentStatus = paymentStatus,
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.Clients.Group($"order-{orderId}")
            .SendAsync("OrderUpdated", notification);

        await _hubContext.Clients.Group("all-orders")
            .SendAsync("OrderUpdated", notification);

        _logger.LogInformation("Notified clients: Order {OrderId} updated - Status: {Status}, Payment: {PaymentStatus}", 
            orderId, status, paymentStatus);
    }

    public async Task NotifyOrderCompleted(Guid orderId)
    {
        var notification = new
        {
            OrderId = orderId,
            Status = "Completed",
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.Clients.Group($"order-{orderId}")
            .SendAsync("OrderCompleted", notification);

        await _hubContext.Clients.Group("all-orders")
            .SendAsync("OrderCompleted", notification);

        _logger.LogInformation("Notified clients: Order {OrderId} completed", orderId);
    }

    public async Task NotifyOrderCancelled(Guid orderId, string reason)
    {
        var notification = new
        {
            OrderId = orderId,
            Status = "Cancelled",
            Reason = reason,
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.Clients.Group($"order-{orderId}")
            .SendAsync("OrderCancelled", notification);

        await _hubContext.Clients.Group("all-orders")
            .SendAsync("OrderCancelled", notification);

        _logger.LogInformation("Notified clients: Order {OrderId} cancelled - Reason: {Reason}", orderId, reason);
    }

    public async Task NotifyPaymentStatusChanged(Guid orderId, string paymentStatus)
    {
        var notification = new
        {
            OrderId = orderId,
            PaymentStatus = paymentStatus,
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.Clients.Group($"order-{orderId}")
            .SendAsync("PaymentStatusChanged", notification);

        await _hubContext.Clients.Group("all-orders")
            .SendAsync("PaymentStatusChanged", notification);

        _logger.LogInformation("Notified clients: Order {OrderId} payment status changed to {PaymentStatus}", 
            orderId, paymentStatus);
    }

    public async Task NotifyAllOrdersChanged()
    {
        await _hubContext.Clients.Group("all-orders")
            .SendAsync("AllOrdersChanged", new { Timestamp = DateTime.UtcNow });

        _logger.LogInformation("Notified clients: All orders changed");
    }
}
