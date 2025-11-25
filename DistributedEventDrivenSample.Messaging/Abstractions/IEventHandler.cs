using DistributedEventDrivenSample.SharedKernel;

namespace DistributedEventDrivenSample.Messaging.Abstractions;

/// <summary>
/// Interface for handling events from message bus
/// </summary>
public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
}
