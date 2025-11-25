namespace DistributedEventDrivenSample.OrderService.Application.Services;

/// <summary>
/// Interface for sending order notifications (to be implemented by API layer)
/// </summary>
public interface IOrderNotificationService
{
    Task NotifyOrderCreated(Guid orderId, string customerId, decimal totalAmount);
    Task NotifyOrderUpdated(Guid orderId, string status, string paymentStatus);
    Task NotifyOrderCompleted(Guid orderId);
    Task NotifyOrderCancelled(Guid orderId, string reason);
    Task NotifyPaymentStatusChanged(Guid orderId, string paymentStatus);
    Task NotifyAllOrdersChanged();
}

/// <summary>
/// Default implementation that does nothing (for when SignalR is not available)
/// </summary>
public class NoOpOrderNotificationService : IOrderNotificationService
{
    public Task NotifyOrderCreated(Guid orderId, string customerId, decimal totalAmount) => Task.CompletedTask;
    public Task NotifyOrderUpdated(Guid orderId, string status, string paymentStatus) => Task.CompletedTask;
    public Task NotifyOrderCompleted(Guid orderId) => Task.CompletedTask;
    public Task NotifyOrderCancelled(Guid orderId, string reason) => Task.CompletedTask;
    public Task NotifyPaymentStatusChanged(Guid orderId, string paymentStatus) => Task.CompletedTask;
    public Task NotifyAllOrdersChanged() => Task.CompletedTask;
}
