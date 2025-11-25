using DistributedEventDrivenSample.SharedKernel;

namespace DistributedEventDrivenSample.Messaging.Abstractions;

/// <summary>
/// Registry for mapping event types to their handlers
/// </summary>
public interface IEventHandlerRegistry
{
    void Register<TEvent, THandler>()
        where TEvent : IIntegrationEvent
        where THandler : IEventHandler<TEvent>;

    Task<bool> HandleAsync(string eventType, string payload, IServiceProvider serviceProvider, CancellationToken cancellationToken = default);
}
