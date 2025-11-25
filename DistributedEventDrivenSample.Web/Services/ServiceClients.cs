using DistributedEventDrivenSample.Web.Models;
using Microsoft.Extensions.Caching.Memory;
using System.Net.Http.Json;

namespace DistributedEventDrivenSample.Web.Services;

/// <summary>
/// HTTP client for interacting with the Order Service API with response caching.
/// </summary>
public sealed class OrderServiceClient
{
    private const string AllOrdersCacheKey = "all-orders";
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromSeconds(30);
    
    private readonly HttpClient _httpClient;
    private readonly ILogger<OrderServiceClient> _logger;
    private readonly IMemoryCache _cache;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrderServiceClient"/> class.
    /// </summary>
    public OrderServiceClient(HttpClient httpClient, ILogger<OrderServiceClient> logger, IMemoryCache cache)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    /// <summary>
    /// Gets all orders with caching support.
    /// </summary>
    public async Task<List<OrderDto>?> GetAllOrdersAsync()
    {
        if (_cache.TryGetValue(AllOrdersCacheKey, out List<OrderDto>? cachedOrders))
        {
            _logger.LogDebug("Returning cached orders list");
            return cachedOrders;
        }

        try
        {
            var orders = await _httpClient.GetFromJsonAsync<List<OrderDto>>("/api/orders");
            
            if (orders != null)
            {
                _cache.Set(AllOrdersCacheKey, orders, CacheExpiration);
            }
            
            return orders;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all orders");
            throw;
        }
    }

    /// <summary>
    /// Creates a new order.
    /// </summary>
    public async Task<CreateOrderResponse?> CreateOrderAsync(CreateOrderRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/api/orders", request);
            response.EnsureSuccessStatusCode();
            
            // Invalidate cache after creating order
            _cache.Remove(AllOrdersCacheKey);
            
            return await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order");
            throw;
        }
    }

    /// <summary>
    /// Gets a specific order by ID with caching support.
    /// </summary>
    public async Task<OrderDto?> GetOrderAsync(Guid orderId)
    {
        var cacheKey = $"order-{orderId}";
        
        if (_cache.TryGetValue(cacheKey, out OrderDto? cachedOrder))
        {
            _logger.LogDebug("Returning cached order {OrderId}", orderId);
            return cachedOrder;
        }

        try
        {
            var order = await _httpClient.GetFromJsonAsync<OrderDto>($"/api/orders/{orderId}");
            
            if (order != null)
            {
                _cache.Set(cacheKey, order, CacheExpiration);
            }
            
            return order;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting order {OrderId}", orderId);
            throw;
        }
    }

    /// <summary>
    /// Cancels an order.
    /// </summary>
    public async Task<bool> CancelOrderAsync(Guid orderId)
    {
        try
        {
            var response = await _httpClient.PostAsync($"/api/orders/{orderId}/cancel", null);
            
            if (response.IsSuccessStatusCode)
            {
                // Invalidate caches after cancellation
                _cache.Remove($"order-{orderId}");
                _cache.Remove(AllOrdersCacheKey);
            }
            
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling order {OrderId}", orderId);
            throw;
        }
    }

    /// <summary>
    /// Invalidates cached order data.
    /// </summary>
    /// <param name="orderId">Optional specific order ID to invalidate, or null to invalidate all.</param>
    public void InvalidateCache(Guid? orderId = null)
    {
        if (orderId.HasValue)
        {
            _cache.Remove($"order-{orderId.Value}");
        }
        _cache.Remove(AllOrdersCacheKey);
    }
}

/// <summary>
/// HTTP client for interacting with the Payment Service API with response caching.
/// </summary>
public sealed class PaymentServiceClient
{
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromSeconds(30);
    
    private readonly HttpClient _httpClient;
    private readonly ILogger<PaymentServiceClient> _logger;
    private readonly IMemoryCache _cache;

    /// <summary>
    /// Initializes a new instance of the <see cref="PaymentServiceClient"/> class.
    /// </summary>
    public PaymentServiceClient(HttpClient httpClient, ILogger<PaymentServiceClient> logger, IMemoryCache cache)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    /// <summary>
    /// Gets payment information for a specific order with caching support.
    /// </summary>
    public async Task<PaymentDto?> GetPaymentByOrderIdAsync(Guid orderId)
    {
        var cacheKey = $"payment-{orderId}";
        
        if (_cache.TryGetValue(cacheKey, out PaymentDto? cachedPayment))
        {
            _logger.LogDebug("Returning cached payment for order {OrderId}", orderId);
            return cachedPayment;
        }

        try
        {
            var payment = await _httpClient.GetFromJsonAsync<PaymentDto>($"/api/payments/order/{orderId}");
            
            if (payment != null)
            {
                _cache.Set(cacheKey, payment, CacheExpiration);
            }
            
            return payment;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment for order {OrderId}", orderId);
            throw;
        }
    }

    /// <summary>
    /// Invalidates cached payment data for a specific order.
    /// </summary>
    public void InvalidateCache(Guid orderId)
    {
        _cache.Remove($"payment-{orderId}");
    }
}
