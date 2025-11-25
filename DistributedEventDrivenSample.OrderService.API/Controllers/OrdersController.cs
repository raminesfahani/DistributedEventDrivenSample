using DistributedEventDrivenSample.OrderService.Application.Commands;
using DistributedEventDrivenSample.OrderService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DistributedEventDrivenSample.OrderService.API.Controllers;

/// <summary>
/// Orders API Controller providing endpoints for order management.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<OrdersController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrdersController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator for CQRS commands and queries.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when mediator or logger is null.</exception>
    public OrdersController(IMediator mediator, ILogger<OrdersController> logger)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets all orders.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of all orders.</returns>
    /// <response code="200">Returns the list of orders.</response>
    /// <response code="400">If the request fails.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllOrders(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Getting all orders");

        var query = new GetAllOrdersQuery();
        var result = await _mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogWarning("Failed to get orders: {Error}", result.Error);
            return BadRequest(new { error = result.Error });
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Creates a new order.
    /// </summary>
    /// <param name="request">The order creation request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created order details.</returns>
    /// <response code="201">Returns the newly created order.</response>
    /// <response code="400">If the request is invalid or creation fails.</response>
    [HttpPost]
    [ProducesResponseType(typeof(CreateOrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateOrder(
        [FromBody] CreateOrderRequest request, 
        CancellationToken cancellationToken)
    {
        // Validate request
        if (request == null)
        {
            return BadRequest(new { error = "Request cannot be null" });
        }

        if (string.IsNullOrWhiteSpace(request.CustomerId))
        {
            return BadRequest(new { error = "CustomerId is required" });
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            return BadRequest(new { error = "At least one order item is required" });
        }

        _logger.LogInformation("Creating order for customer {CustomerId} with {ItemCount} items", 
            request.CustomerId, request.Items.Count);

        var command = new CreateOrderCommand(
            request.CustomerId,
            request.Items.Select(i => new OrderItemDto(
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.UnitPrice)).ToList());

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogWarning("Failed to create order for customer {CustomerId}: {Error}", 
                request.CustomerId, result.Error);
            return BadRequest(new { error = result.Error });
        }

        _logger.LogInformation("Order {OrderId} created successfully for customer {CustomerId}", 
            result.Value, request.CustomerId);

        return CreatedAtAction(
            nameof(GetOrder),
            new { id = result.Value },
            new CreateOrderResponse(result.Value));
    }

    /// <summary>
    /// Gets an order by its ID.
    /// </summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The order details.</returns>
    /// <response code="200">Returns the order.</response>
    /// <response code="404">If the order is not found.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { error = "Invalid order ID" });
        }

        _logger.LogInformation("Getting order {OrderId}", id);

        var query = new GetOrderByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogWarning("Order {OrderId} not found", id);
            return NotFound(new { error = result.Error });
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Cancels an order.
    /// </summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The cancellation result.</returns>
    /// <response code="200">If the order was cancelled successfully.</response>
    /// <response code="400">If the cancellation fails.</response>
    /// <response code="404">If the order is not found.</response>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelOrder(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { error = "Invalid order ID" });
        }

        _logger.LogInformation("Cancelling order {OrderId}", id);

        var command = new CancelOrderCommand(id);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogWarning("Failed to cancel order {OrderId}: {Error}", id, result.Error);
            
            // Use ordinal comparison for culture-invariant string comparison
            if (result.Error.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(new { error = result.Error });
            }
            
            return BadRequest(new { error = result.Error });
        }

        _logger.LogInformation("Order {OrderId} cancelled successfully", id);

        return Ok(new { message = "Order cancelled successfully" });
    }

    /// <summary>
    /// Health check endpoint.
    /// </summary>
    /// <returns>Health status of the service.</returns>
    /// <response code="200">Service is healthy.</response>
    [HttpGet("/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy", service = "OrderService", timestamp = DateTime.UtcNow });
    }
}

/// <summary>
/// Request model for creating an order.
/// </summary>
/// <param name="CustomerId">The customer identifier.</param>
/// <param name="Items">The list of order items.</param>
public record CreateOrderRequest(
    string CustomerId,
    List<OrderItemRequest> Items);

/// <summary>
/// Request model for an order item.
/// </summary>
/// <param name="ProductId">The product identifier.</param>
/// <param name="ProductName">The product name.</param>
/// <param name="Quantity">The quantity ordered.</param>
/// <param name="UnitPrice">The unit price.</param>
public record OrderItemRequest(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice);

/// <summary>
/// Response model for order creation.
/// </summary>
/// <param name="OrderId">The created order identifier.</param>
public record CreateOrderResponse(Guid OrderId);
