using Confluent.Kafka;
using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.SharedKernel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DistributedEventDrivenSample.Messaging.Kafka;

/// <summary>
/// Kafka implementation of event publisher with optimized batching and compression.
/// </summary>
public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="KafkaEventPublisher"/> class.
    /// </summary>
    public KafkaEventPublisher(IConfiguration configuration, ILogger<KafkaEventPublisher> logger)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;

        var bootstrapServers = configuration.GetConnectionString("kafka") 
                               ?? configuration["Kafka:BootstrapServers"] 
                               ?? "localhost:9092";

        _logger.LogInformation("Kafka Publisher connecting to: {BootstrapServers}", bootstrapServers);

        var config = new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true,
            MaxInFlight = 5,
            MessageSendMaxRetries = 3,
            CompressionType = CompressionType.Snappy,
            LingerMs = 10, // Allow batching for up to 10ms
            BatchSize = 32768, // 32KB batch size for better throughput
            BatchNumMessages = 100, // Max messages per batch
            QueueBufferingMaxMessages = 1000000,
            QueueBufferingMaxKbytes = 1048576
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    /// <inheritdoc/>
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        ArgumentNullException.ThrowIfNull(@event);

        try
        {
            var topicName = KafkaTopicNameHelper.Sanitize(@event.EventType);
            var message = CreateMessage(@event);

            var result = await _producer.ProduceAsync(topicName, message, cancellationToken);

            _logger.LogInformation(
                "Published event {EventType} with ID {EventId} to topic {Topic} partition {Partition}",
                @event.EventType,
                @event.EventId,
                topicName,
                result.Partition.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish event {EventType} with ID {EventId}",
                @event.EventType,
                @event.EventId);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task PublishBatchAsync<TEvent>(IEnumerable<TEvent> events, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        ArgumentNullException.ThrowIfNull(events);

        var eventsList = events as List<TEvent> ?? events.ToList();
        
        if (eventsList.Count == 0)
        {
            return;
        }

        var publishTasks = new List<Task<DeliveryResult<string, string>>>(eventsList.Count);
        var messages = new List<(string Topic, Message<string, string> Message, TEvent Event)>(eventsList.Count);

        try
        {
            // Prepare all messages first
            foreach (var @event in eventsList)
            {
                var topicName = KafkaTopicNameHelper.Sanitize(@event.EventType);
                var message = CreateMessage(@event);
                messages.Add((topicName, message, @event));
            }

            // Send all messages asynchronously (leverages Kafka's internal batching)
            foreach (var (topic, message, _) in messages)
            {
                var task = _producer.ProduceAsync(topic, message, cancellationToken);
                publishTasks.Add(task);
            }

            // Wait for all to complete
            var results = await Task.WhenAll(publishTasks);

            // Log results
            for (var i = 0; i < results.Length; i++)
            {
                var result = results[i];
                var (topic, _, @event) = messages[i];

                _logger.LogInformation(
                    "Batch published event {EventType} with ID {EventId} to topic {Topic} partition {Partition}",
                    @event.EventType,
                    @event.EventId,
                    topic,
                    result.Partition.Value);
            }

            // Flush to ensure delivery
            _producer.Flush(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish batch of {Count} events", eventsList.Count);
            throw;
        }
    }

    /// <summary>
    /// Creates a Kafka message from an integration event.
    /// </summary>
    private static Message<string, string> CreateMessage<TEvent>(TEvent @event)
        where TEvent : IIntegrationEvent
    {
        var headers = new Headers
        {
            { "event-type", System.Text.Encoding.UTF8.GetBytes(@event.EventType) },
            { "event-id", System.Text.Encoding.UTF8.GetBytes(@event.EventId.ToString()) },
            { "occurred-on", System.Text.Encoding.UTF8.GetBytes(@event.OccurredOn.ToString("O")) }
        };

        return new Message<string, string>
        {
            Key = @event.EventId.ToString(),
            Value = JsonSerializer.Serialize(@event),
            Headers = headers
        };
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _producer?.Flush(TimeSpan.FromSeconds(10));
        _producer?.Dispose();
    }
}
