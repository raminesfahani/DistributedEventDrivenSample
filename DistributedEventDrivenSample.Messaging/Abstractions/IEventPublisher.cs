using DistributedEventDrivenSample.SharedKernel;

namespace DistributedEventDrivenSample.Messaging.Abstractions;

/// <summary>
/// Interface for publishing events to message bus
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent;

    Task PublishBatchAsync<TEvent>(IEnumerable<TEvent> events, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent;
}
