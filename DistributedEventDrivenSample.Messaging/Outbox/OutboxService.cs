using System.Text.Json;
using DistributedEventDrivenSample.SharedKernel;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.Messaging.Outbox;

/// <summary>
/// Service for storing events in outbox for reliable delivery
/// </summary>
public class OutboxService : IOutboxService
{
    private readonly IOutboxRepository _outboxRepository;
    private readonly ILogger<OutboxService> _logger;

    public OutboxService(IOutboxRepository outboxRepository, ILogger<OutboxService> logger)
    {
        _outboxRepository = outboxRepository;
        _logger = logger;
    }

    public async Task StoreEventAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        try
        {
            var outboxMessage = new OutboxMessage
            {
                Id = Guid.NewGuid(),
                EventType = @event.EventType,
                Payload = JsonSerializer.Serialize(@event),
                CreatedAt = DateTime.UtcNow,
                Status = OutboxMessageStatus.Pending,
                RetryCount = 0
            };

            await _outboxRepository.AddAsync(outboxMessage, cancellationToken);
            
            _logger.LogInformation(
                "Stored event {EventType} with ID {EventId} in outbox",
                @event.EventType,
                @event.EventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to store event {EventType} with ID {EventId} in outbox",
                @event.EventType,
                @event.EventId);
            throw;
        }
    }

    public async Task<IEnumerable<OutboxMessage>> GetPendingMessagesAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        return await _outboxRepository.GetPendingMessagesAsync(batchSize, cancellationToken);
    }

    public async Task MarkAsProcessingAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var message = new OutboxMessage { Id = messageId, Status = OutboxMessageStatus.Processing };
        await _outboxRepository.UpdateAsync(message, cancellationToken);
    }

    public async Task MarkAsCompletedAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var message = new OutboxMessage
        {
            Id = messageId,
            Status = OutboxMessageStatus.Completed,
            ProcessedAt = DateTime.UtcNow
        };
        await _outboxRepository.UpdateAsync(message, cancellationToken);
    }

    public async Task MarkAsFailedAsync(Guid messageId, string error, int retryCount, CancellationToken cancellationToken = default)
    {
        const int maxRetries = 5;
        
        if (retryCount >= maxRetries)
        {
            await _outboxRepository.MarkAsDeadLetterAsync(messageId, error, cancellationToken);
            _logger.LogWarning(
                "Message {MessageId} moved to dead letter queue after {RetryCount} retries. Error: {Error}",
                messageId,
                retryCount,
                error);
        }
        else
        {
            var nextRetryAt = DateTime.UtcNow.AddMinutes(Math.Pow(2, retryCount)); // Exponential backoff
            
            var message = new OutboxMessage
            {
                Id = messageId,
                Status = OutboxMessageStatus.Failed,
                Error = error,
                RetryCount = retryCount + 1,
                NextRetryAt = nextRetryAt
            };
            
            await _outboxRepository.UpdateAsync(message, cancellationToken);
            
            _logger.LogWarning(
                "Message {MessageId} marked as failed. Retry count: {RetryCount}. Next retry at: {NextRetryAt}",
                messageId,
                retryCount + 1,
                nextRetryAt);
        }
    }
}

public interface IOutboxService
{
    Task StoreEventAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent;
    
    Task<IEnumerable<OutboxMessage>> GetPendingMessagesAsync(int batchSize, CancellationToken cancellationToken = default);
    
    Task MarkAsProcessingAsync(Guid messageId, CancellationToken cancellationToken = default);
    
    Task MarkAsCompletedAsync(Guid messageId, CancellationToken cancellationToken = default);
    
    Task MarkAsFailedAsync(Guid messageId, string error, int retryCount, CancellationToken cancellationToken = default);
}
