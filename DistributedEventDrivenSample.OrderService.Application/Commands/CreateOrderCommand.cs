using DistributedEventDrivenSample.OrderService.Application.Queries;
using DistributedEventDrivenSample.OrderService.Application.Services;
using DistributedEventDrivenSample.OrderService.Domain.Aggregates;
using DistributedEventDrivenSample.OrderService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.OrderService.Application.Commands;

/// <summary>
/// Command to create a new order.
/// </summary>
/// <param name="CustomerId">The customer identifier.</param>
/// <param name="Items">The list of order items.</param>
public record CreateOrderCommand(
    string CustomerId,
    List<OrderItemDto> Items) : IRequest<Result<Guid>>;

/// <summary>
/// Handler for the <see cref="CreateOrderCommand"/>.
/// </summary>
public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Result<Guid>>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMediator _mediator;
    private readonly IOrderNotificationService _notificationService;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateOrderCommandHandler"/> class.
    /// </summary>
    public CreateOrderCommandHandler(
        IOrderRepository orderRepository,
        IMediator mediator,
        IOrderNotificationService notificationService,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<Result<Guid>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Validate request
            if (string.IsNullOrWhiteSpace(request.CustomerId))
            {
                return Result.Failure<Guid>("Customer ID cannot be empty");
            }

            if (request.Items == null || request.Items.Count == 0)
            {
                return Result.Failure<Guid>("Order must have at least one item");
            }

            // Validate items
            foreach (var item in request.Items)
            {
                if (item.Quantity <= 0)
                {
                    return Result.Failure<Guid>($"Invalid quantity for product {item.ProductName}");
                }

                if (item.UnitPrice <= 0)
                {
                    return Result.Failure<Guid>($"Invalid price for product {item.ProductName}");
                }
            }

            // Create order items
            var orderItems = request.Items
                .Select(item => new OrderItem(item.ProductId, item.ProductName, item.Quantity, item.UnitPrice))
                .ToList();

            // Create order aggregate
            var order = new Order(request.CustomerId, orderItems);

            // Save order
            await _orderRepository.AddAsync(order, cancellationToken);

            _logger.LogInformation(
                "Order {OrderId} created for customer {CustomerId} with {ItemCount} items and total amount {TotalAmount:C}",
                order.Id,
                request.CustomerId,
                orderItems.Count,
                order.TotalAmount);

            // Send SignalR notifications in parallel
            var notificationTasks = new[]
            {
                _notificationService.NotifyOrderCreated(order.Id, order.CustomerId, order.TotalAmount),
                _notificationService.NotifyAllOrdersChanged()
            };
            await Task.WhenAll(notificationTasks);

            // Publish domain events in batch
            if (order.DomainEvents.Any())
            {
                var publishTasks = order.DomainEvents
                    .Select(domainEvent => _mediator.Publish(domainEvent, cancellationToken))
                    .ToList();

                await Task.WhenAll(publishTasks);
                order.ClearDomainEvents();
            }

            return Result.Success(order.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order for customer {CustomerId}", request.CustomerId);
            return Result.Failure<Guid>($"Failed to create order: {ex.Message}");
        }
    }
}
