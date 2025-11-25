using Microsoft.AspNetCore.SignalR.Client;

namespace DistributedEventDrivenSample.Web.Services;

/// <summary>
/// SignalR client service for real-time order updates
/// </summary>
public class OrderSignalRService : IAsyncDisposable
{
    private readonly ILogger<OrderSignalRService> _logger;
    private HubConnection? _hubConnection;
    private readonly string _hubUrl;

    public OrderSignalRService(IConfiguration configuration, ILogger<OrderSignalRService> logger)
    {
        _logger = logger;
        // Get Order Service URL from configuration
        var orderServiceUrl = configuration["services:orderservice:https:0"] 
            ?? configuration["services:orderservice:http:0"]
            ?? "https://localhost:7001"; // Fallback
        _hubUrl = $"{orderServiceUrl}/hubs/orders";
    }

    public event Func<OrderNotification, Task>? OrderCreated;
    public event Func<OrderNotification, Task>? OrderUpdated;
    public event Func<OrderNotification, Task>? OrderCompleted;
    public event Func<OrderNotification, Task>? OrderCancelled;
    public event Func<PaymentStatusNotification, Task>? PaymentStatusChanged;
    public event Func<Task>? AllOrdersChanged;

    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;

    public async Task StartAsync()
    {
        if (_hubConnection != null)
            return;

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(_hubUrl, options =>
            {
                options.AccessTokenProvider = async () => await Task.FromResult<string?>(null);
            })
            .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10) })
            .Build();

        // Register event handlers
        _hubConnection.On<OrderNotification>("OrderCreated", async (notification) =>
        {
            _logger.LogInformation("Received OrderCreated notification for {OrderId}", notification.OrderId);
            if (OrderCreated != null)
                await OrderCreated.Invoke(notification);
        });

        _hubConnection.On<OrderNotification>("OrderUpdated", async (notification) =>
        {
            _logger.LogInformation("Received OrderUpdated notification for {OrderId}", notification.OrderId);
            if (OrderUpdated != null)
                await OrderUpdated.Invoke(notification);
        });

        _hubConnection.On<OrderNotification>("OrderCompleted", async (notification) =>
        {
            _logger.LogInformation("Received OrderCompleted notification for {OrderId}", notification.OrderId);
            if (OrderCompleted != null)
                await OrderCompleted.Invoke(notification);
        });

        _hubConnection.On<OrderNotification>("OrderCancelled", async (notification) =>
        {
            _logger.LogInformation("Received OrderCancelled notification for {OrderId}", notification.OrderId);
            if (OrderCancelled != null)
                await OrderCancelled.Invoke(notification);
        });

        _hubConnection.On<PaymentStatusNotification>("PaymentStatusChanged", async (notification) =>
        {
            _logger.LogInformation("Received PaymentStatusChanged notification for {OrderId}", notification.OrderId);
            if (PaymentStatusChanged != null)
                await PaymentStatusChanged.Invoke(notification);
        });

        _hubConnection.On("AllOrdersChanged", async () =>
        {
            _logger.LogInformation("Received AllOrdersChanged notification");
            if (AllOrdersChanged != null)
                await AllOrdersChanged.Invoke();
        });

        _hubConnection.Reconnecting += error =>
        {
            _logger.LogWarning("SignalR connection lost. Reconnecting...");
            return Task.CompletedTask;
        };

        _hubConnection.Reconnected += connectionId =>
        {
            _logger.LogInformation("SignalR reconnected with connection ID: {ConnectionId}", connectionId);
            return Task.CompletedTask;
        };

        _hubConnection.Closed += error =>
        {
            _logger.LogError(error, "SignalR connection closed");
            return Task.CompletedTask;
        };

        try
        {
            await _hubConnection.StartAsync();
            _logger.LogInformation("SignalR connection established to {HubUrl}", _hubUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start SignalR connection to {HubUrl}", _hubUrl);
        }
    }

    public async Task StopAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.StopAsync();
            _logger.LogInformation("SignalR connection stopped");
        }
    }

    public async Task SubscribeToOrderAsync(Guid orderId)
    {
        if (_hubConnection?.State == HubConnectionState.Connected)
        {
            await _hubConnection.InvokeAsync("SubscribeToOrder", orderId.ToString());
            _logger.LogInformation("Subscribed to order {OrderId}", orderId);
        }
    }

    public async Task UnsubscribeFromOrderAsync(Guid orderId)
    {
        if (_hubConnection?.State == HubConnectionState.Connected)
        {
            await _hubConnection.InvokeAsync("UnsubscribeFromOrder", orderId.ToString());
            _logger.LogInformation("Unsubscribed from order {OrderId}", orderId);
        }
    }

    public async Task SubscribeToAllOrdersAsync()
    {
        if (_hubConnection?.State == HubConnectionState.Connected)
        {
            await _hubConnection.InvokeAsync("SubscribeToAllOrders");
            _logger.LogInformation("Subscribed to all orders");
        }
    }

    public async Task UnsubscribeFromAllOrdersAsync()
    {
        if (_hubConnection?.State == HubConnectionState.Connected)
        {
            await _hubConnection.InvokeAsync("UnsubscribeFromAllOrders");
            _logger.LogInformation("Unsubscribed from all orders");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
        }
    }
}

// Notification models
public record OrderNotification(
    Guid OrderId,
    string? CustomerId = null,
    decimal? TotalAmount = null,
    string? Status = null,
    string? PaymentStatus = null,
    string? Reason = null,
    DateTime? Timestamp = null);

public record PaymentStatusNotification(
    Guid OrderId,
    string PaymentStatus,
    DateTime? Timestamp = null);
