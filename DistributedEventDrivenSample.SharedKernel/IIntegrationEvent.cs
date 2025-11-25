namespace DistributedEventDrivenSample.SharedKernel;

/// <summary>
/// Marker interface for integration events that cross bounded contexts
/// </summary>
public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
    string EventType { get; }
}
