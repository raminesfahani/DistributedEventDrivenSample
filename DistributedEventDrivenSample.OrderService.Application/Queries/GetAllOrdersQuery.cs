using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.Queries;

/// <summary>
/// Query to get all orders.
/// </summary>
public record GetAllOrdersQuery : IRequest<Result<List<OrderDto>>>;

/// <summary>
/// Handler for the <see cref="GetAllOrdersQuery"/>.
/// </summary>
public sealed class GetAllOrdersQueryHandler : IRequestHandler<GetAllOrdersQuery, Result<List<OrderDto>>>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<GetAllOrdersQueryHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetAllOrdersQueryHandler"/> class.
    /// </summary>
    public GetAllOrdersQueryHandler(
        IOrderRepository orderRepository,
        ILogger<GetAllOrdersQueryHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<Result<List<OrderDto>>> Handle(GetAllOrdersQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            _logger.LogDebug("Retrieving all orders");

            var orders = await _orderRepository.GetAllAsync(cancellationToken);
            var ordersList = orders.ToList();

            var orderDtos = ordersList.Select(order => new OrderDto(
                order.Id,
                order.CustomerId,
                order.Status.ToString(),
                order.TotalAmount,
                order.PaymentStatus.ToString(),
                order.Items.Select(i => new OrderItemDto(
                    i.ProductId,
                    i.ProductName,
                    i.Quantity,
                    i.UnitPrice)).ToList()
            )).ToList();

            _logger.LogInformation("Retrieved {OrderCount} orders", orderDtos.Count);
            return Result.Success(orderDtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all orders");
            return Result.Failure<List<OrderDto>>($"Failed to retrieve orders: {ex.Message}");
        }
    }
}
