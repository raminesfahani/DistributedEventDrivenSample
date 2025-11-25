using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.Queries;

/// <summary>
/// Query to get an order by its ID.
/// </summary>
/// <param name="OrderId">The order identifier.</param>
public record GetOrderByIdQuery(Guid OrderId) : IRequest<Result<OrderDto>>;

/// <summary>
/// Handler for the <see cref="GetOrderByIdQuery"/>.
/// </summary>
public sealed class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, Result<OrderDto>>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<GetOrderByIdQueryHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetOrderByIdQueryHandler"/> class.
    /// </summary>
    public GetOrderByIdQueryHandler(
        IOrderRepository orderRepository,
        ILogger<GetOrderByIdQueryHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<Result<OrderDto>> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.OrderId == Guid.Empty)
        {
            _logger.LogWarning("Invalid order ID provided");
            return Result.Failure<OrderDto>("Invalid order ID");
        }

        try
        {
            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);

            if (order == null)
            {
                _logger.LogInformation("Order {OrderId} not found", request.OrderId);
                return Result.Failure<OrderDto>($"Order {request.OrderId} not found");
            }

            var dto = new OrderDto(
                order.Id,
                order.CustomerId,
                order.Status.ToString(),
                order.TotalAmount,
                order.PaymentStatus.ToString(),
                order.Items.Select(i => new OrderItemDto(
                    i.ProductId,
                    i.ProductName,
                    i.Quantity,
                    i.UnitPrice)).ToList());

            _logger.LogDebug("Retrieved order {OrderId} for customer {CustomerId}", order.Id, order.CustomerId);
            return Result.Success(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", request.OrderId);
            return Result.Failure<OrderDto>($"Error retrieving order: {ex.Message}");
        }
    }
}

/// <summary>
/// Data transfer object representing an order.
/// </summary>
public record OrderDto(
    Guid Id,
    string CustomerId,
    string Status,
    decimal TotalAmount,
    string PaymentStatus,
    List<OrderItemDto> Items);

/// <summary>
/// Data transfer object representing an order item.
/// </summary>
public record OrderItemDto(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice);
