namespace DistributedEventDrivenSample.Messaging.Outbox;

/// <summary>
/// Repository for managing outbox messages
/// </summary>
public interface IOutboxRepository
{
    Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<IEnumerable<OutboxMessage>> GetPendingMessagesAsync(int batchSize, CancellationToken cancellationToken = default);
    Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<IEnumerable<OutboxMessage>> GetRetryableMessagesAsync(int batchSize, CancellationToken cancellationToken = default);
    Task MarkAsDeadLetterAsync(Guid messageId, string error, CancellationToken cancellationToken = default);
}
