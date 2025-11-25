using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.SharedKernel;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Text.Json;

namespace DistributedEventDrivenSample.Messaging.Kafka;

/// <summary>
/// Implementation of event handler registry
/// </summary>
public class EventHandlerRegistry : IEventHandlerRegistry
{
    private readonly ConcurrentDictionary<string, (Type EventType, Type HandlerType)> _registrations = new();

    public void Register<TEvent, THandler>()
        where TEvent : IIntegrationEvent
        where THandler : IEventHandler<TEvent>
    {
        var eventType = typeof(TEvent);
        var handlerType = typeof(THandler);
        var eventTypeName = eventType.Name;

        _registrations[eventTypeName] = (eventType, handlerType);
    }

    public async Task<bool> HandleAsync(string eventTypeName, string payload, IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        if (!_registrations.TryGetValue(eventTypeName, out var registration))
        {
            return false;
        }

        var (eventType, handlerType) = registration;

        // Deserialize the event
        var @event = JsonSerializer.Deserialize(payload, eventType);
        if (@event == null)
        {
            return false;
        }

        // Resolve the handler
        var handler = serviceProvider.GetService(handlerType);
        if (handler == null)
        {
            return false;
        }

        // Invoke the HandleAsync method
        var handleMethod = handlerType.GetMethod("HandleAsync");
        if (handleMethod == null)
        {
            return false;
        }

        var task = (Task?)handleMethod.Invoke(handler, new[] { @event, cancellationToken });
        if (task != null)
        {
            await task;
            return true;
        }

        return false;
    }
}
