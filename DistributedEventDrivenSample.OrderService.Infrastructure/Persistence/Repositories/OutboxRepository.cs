using DistributedEventDrivenSample.Messaging.Outbox;
using Microsoft.EntityFrameworkCore;

namespace DistributedEventDrivenSample.OrderService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for Outbox messages
/// </summary>
public class OutboxRepository : IOutboxRepository
{
    private readonly OrderDbContext _context;

    public OutboxRepository(OrderDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        await _context.OutboxMessages.AddAsync(message, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<OutboxMessage>> GetPendingMessagesAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        return await _context.OutboxMessages
            .Where(m => m.Status == OutboxMessageStatus.Pending)
            .OrderBy(m => m.CreatedAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        var existing = await _context.OutboxMessages.FindAsync(new object[] { message.Id }, cancellationToken);
        if (existing != null)
        {
            // Only update fields that are actually set in the incoming message
            // This prevents overwriting EventType and Payload with empty values
            
            if (message.Status != default)
                existing.Status = message.Status;
            
            if (message.ProcessedAt.HasValue)
                existing.ProcessedAt = message.ProcessedAt;
            
            if (!string.IsNullOrEmpty(message.Error))
                existing.Error = message.Error;
            
            if (message.NextRetryAt.HasValue)
                existing.NextRetryAt = message.NextRetryAt;
            
            if (message.RetryCount > 0)
                existing.RetryCount = message.RetryCount;
            
            // Only update EventType and Payload if they are provided (not empty)
            if (!string.IsNullOrEmpty(message.EventType))
                existing.EventType = message.EventType;
            
            if (!string.IsNullOrEmpty(message.Payload))
                existing.Payload = message.Payload;
            
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<IEnumerable<OutboxMessage>> GetRetryableMessagesAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.OutboxMessages
            .Where(m => m.Status == OutboxMessageStatus.Failed &&
                       m.NextRetryAt.HasValue &&
                       m.NextRetryAt.Value <= now)
            .OrderBy(m => m.NextRetryAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkAsDeadLetterAsync(Guid messageId, string error, CancellationToken cancellationToken = default)
    {
        var message = await _context.OutboxMessages.FindAsync(new object[] { messageId }, cancellationToken);
        if (message != null)
        {
            message.Status = OutboxMessageStatus.DeadLetter;
            message.Error = error;
            message.ProcessedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
