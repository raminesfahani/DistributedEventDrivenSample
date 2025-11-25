using DistributedEventDrivenSample.PaymentService.Domain.Aggregates;

namespace DistributedEventDrivenSample.PaymentService.Domain.Repositories;

/// <summary>
/// Repository interface for Payment aggregate
/// </summary>
public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Payment?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Payment> AddAsync(Payment payment, CancellationToken cancellationToken = default);
    Task UpdateAsync(Payment payment, CancellationToken cancellationToken = default);
    Task<IEnumerable<Payment>> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default);
}
