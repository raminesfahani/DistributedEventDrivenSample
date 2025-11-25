using Microsoft.AspNetCore.SignalR;

namespace DistributedEventDrivenSample.OrderService.API.Hubs;

/// <summary>
/// SignalR Hub for real-time order updates
/// </summary>
public class OrderHub : Hub
{
    private readonly ILogger<OrderHub> _logger;

    public OrderHub(ILogger<OrderHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Subscribe to updates for a specific order
    /// </summary>
    public async Task SubscribeToOrder(string orderId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");
        _logger.LogInformation("Client {ConnectionId} subscribed to order {OrderId}", Context.ConnectionId, orderId);
    }

    /// <summary>
    /// Unsubscribe from updates for a specific order
    /// </summary>
    public async Task UnsubscribeFromOrder(string orderId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"order-{orderId}");
        _logger.LogInformation("Client {ConnectionId} unsubscribed from order {OrderId}", Context.ConnectionId, orderId);
    }

    /// <summary>
    /// Subscribe to all orders updates
    /// </summary>
    public async Task SubscribeToAllOrders()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "all-orders");
        _logger.LogInformation("Client {ConnectionId} subscribed to all orders", Context.ConnectionId);
    }

    /// <summary>
    /// Unsubscribe from all orders updates
    /// </summary>
    public async Task UnsubscribeFromAllOrders()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "all-orders");
        _logger.LogInformation("Client {ConnectionId} unsubscribed from all orders", Context.ConnectionId);
    }
}
