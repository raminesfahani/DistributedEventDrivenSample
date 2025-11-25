using DistributedEventDrivenSample.PaymentService.Domain.Repositories;
using DistributedEventDrivenSample.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.PaymentService.Application.Queries;

/// <summary>
/// Query to get payment details by order ID.
/// </summary>
/// <param name="OrderId">The order identifier.</param>
public record GetPaymentByOrderIdQuery(Guid OrderId) : IRequest<Result<PaymentDto>>;

/// <summary>
/// Handler for the <see cref="GetPaymentByOrderIdQuery"/>.
/// </summary>
public sealed class GetPaymentByOrderIdQueryHandler : IRequestHandler<GetPaymentByOrderIdQuery, Result<PaymentDto>>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly ILogger<GetPaymentByOrderIdQueryHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPaymentByOrderIdQueryHandler"/> class.
    /// </summary>
    /// <param name="paymentRepository">The payment repository.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public GetPaymentByOrderIdQueryHandler(
        IPaymentRepository paymentRepository,
        ILogger<GetPaymentByOrderIdQueryHandler> logger)
    {
        _paymentRepository = paymentRepository ?? throw new ArgumentNullException(nameof(paymentRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<Result<PaymentDto>> Handle(GetPaymentByOrderIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.OrderId == Guid.Empty)
        {
            _logger.LogWarning("Invalid order ID provided for payment query");
            return Result.Failure<PaymentDto>("Invalid order ID");
        }

        try
        {
            var payment = await _paymentRepository.GetByOrderIdAsync(request.OrderId, cancellationToken);

            if (payment == null)
            {
                _logger.LogInformation("Payment not found for order {OrderId}", request.OrderId);
                return Result.Failure<PaymentDto>($"Payment for order {request.OrderId} not found");
            }

            var dto = new PaymentDto(
                payment.Id,
                payment.OrderId,
                payment.CustomerId,
                payment.Amount,
                payment.Status.ToString(),
                payment.Method.ToString(),
                payment.TransactionId,
                payment.FailureReason,
                payment.ProcessedAt);

            _logger.LogDebug("Retrieved payment {PaymentId} for order {OrderId}", payment.Id, request.OrderId);
            return Result.Success(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payment for order {OrderId}", request.OrderId);
            return Result.Failure<PaymentDto>($"Error retrieving payment: {ex.Message}");
        }
    }
}

/// <summary>
/// Data transfer object representing payment details.
/// </summary>
/// <param name="Id">The payment identifier.</param>
/// <param name="OrderId">The associated order identifier.</param>
/// <param name="CustomerId">The customer identifier.</param>
/// <param name="Amount">The payment amount.</param>
/// <param name="Status">The payment status.</param>
/// <param name="Method">The payment method used.</param>
/// <param name="TransactionId">The transaction identifier from payment gateway.</param>
/// <param name="FailureReason">The reason for payment failure, if applicable.</param>
/// <param name="ProcessedAt">The timestamp when payment was processed.</param>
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
