using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.Messaging.Outbox;

/// <summary>
/// Background service that processes outbox messages and publishes them to Kafka.
/// Optimized for high throughput with producer reuse, topic caching, and batch processing.
/// </summary>
public sealed class OutboxProcessor : BackgroundService
{
    private const int BatchSize = 50;
    private const int MaxRetryCount = 999; // Threshold for dead letter queue
    
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OutboxProcessor> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(5);
    private readonly HashSet<string> _initializedTopics = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _topicLock = new();
    
    private IProducer<string, string>? _producer;

    /// <summary>
    /// Initializes a new instance of the <see cref="OutboxProcessor"/> class.
    /// </summary>
    public OutboxProcessor(
        IServiceScopeFactory serviceScopeFactory,
        IConfiguration configuration,
        ILogger<OutboxProcessor> logger)
    {
        _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox processor started");

        // Wait for Kafka to be ready
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

        // Initialize producer once for reuse
        InitializeProducer();

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessOutboxMessagesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing outbox messages");
                }

                await Task.Delay(_interval, stoppingToken);
            }
        }
        finally
        {
            _producer?.Dispose();
            _logger.LogInformation("Outbox processor stopped");
        }
    }

    /// <summary>
    /// Initializes the Kafka producer with optimized configuration for batching and compression.
    /// </summary>
    private void InitializeProducer()
    {
        var bootstrapServers = _configuration.GetConnectionString("kafka") 
                               ?? _configuration["Kafka:BootstrapServers"] 
                               ?? "localhost:9092";

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true,
            MaxInFlight = 5,
            MessageSendMaxRetries = 3,
            LingerMs = 10, // Batch messages for up to 10ms
            BatchSize = 16384, // 16KB batches
            CompressionType = CompressionType.Snappy,
            AllowAutoCreateTopics = true
        };

        _producer = new ProducerBuilder<string, string>(producerConfig).Build();
        _logger.LogInformation("Kafka producer initialized with batching support");
    }

    /// <summary>
    /// Processes a batch of pending outbox messages.
    /// </summary>
    private async Task ProcessOutboxMessagesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var outboxService = scope.ServiceProvider.GetRequiredService<IOutboxService>();
        
        var messagesEnumerable = await outboxService.GetPendingMessagesAsync(BatchSize, cancellationToken);
        var messages = messagesEnumerable.ToList();

        if (messages.Count == 0)
        {
            return;
        }

        // Separate valid and invalid messages in a single pass
        var (validMessages, invalidMessages) = PartitionMessages(messages);

        // Handle corrupted messages
        if (invalidMessages.Count > 0)
        {
            await ProcessInvalidMessagesAsync(outboxService, invalidMessages, cancellationToken);
        }

        if (validMessages.Count == 0)
        {
            return;
        }

        // Ensure topics exist (with caching)
        await EnsureTopicsInitializedAsync(validMessages, scope, cancellationToken);

        // Publish valid messages in batch
        await PublishMessagesAsync(outboxService, validMessages, cancellationToken);
    }

    /// <summary>
    /// Partitions messages into valid and invalid based on EventType presence.
    /// </summary>
    private static (List<OutboxMessage> Valid, List<OutboxMessage> Invalid) PartitionMessages(
        List<OutboxMessage> messages)
    {
        var validMessages = new List<OutboxMessage>(messages.Count);
        var invalidMessages = new List<OutboxMessage>();

        foreach (var message in messages)
        {
            if (string.IsNullOrWhiteSpace(message.EventType))
            {
                invalidMessages.Add(message);
            }
            else
            {
                validMessages.Add(message);
            }
        }

        return (validMessages, invalidMessages);
    }

    /// <summary>
    /// Processes invalid messages by moving them to the dead letter queue.
    /// </summary>
    private async Task ProcessInvalidMessagesAsync(
        IOutboxService outboxService, 
        List<OutboxMessage> invalidMessages, 
        CancellationToken cancellationToken)
    {
        var tasks = invalidMessages.Select(async message =>
        {
            _logger.LogError(
                "Outbox message {MessageId} has null or empty EventType. Moving to dead letter queue",
                message.Id);

            try
            {
                await outboxService.MarkAsFailedAsync(
                    message.Id,
                    "EventType is null or empty - corrupted outbox message",
                    MaxRetryCount,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark message {MessageId} as dead letter", message.Id);
            }
        });

        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Ensures required Kafka topics exist, using a cache to avoid redundant checks.
    /// </summary>
    private async Task EnsureTopicsInitializedAsync(
        List<OutboxMessage> validMessages,
        IServiceScope scope,
        CancellationToken cancellationToken)
    {
        // Extract unique topics that haven't been initialized
        var uninitializedTopics = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        
        lock (_topicLock)
        {
            foreach (var message in validMessages)
            {
                var topicName = Kafka.KafkaTopicNameHelper.Sanitize(message.EventType);
                if (!_initializedTopics.Contains(topicName))
                {
                    uninitializedTopics.Add(topicName);
                }
            }
        }

        if (uninitializedTopics.Count == 0)
        {
            return;
        }

        try
        {
            var topicInitializer = new Messaging.Kafka.KafkaTopicInitializer(
                _configuration,
                scope.ServiceProvider.GetRequiredService<ILogger<Messaging.Kafka.KafkaTopicInitializer>>());
            
            await topicInitializer.EnsureTopicsExistAsync(uninitializedTopics.ToArray(), cancellationToken);
            
            lock (_topicLock)
            {
                foreach (var topic in uninitializedTopics)
                {
                    _initializedTopics.Add(topic);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not initialize topics, will retry on next batch");
        }
    }

    /// <summary>
    /// Publishes messages to Kafka in parallel and updates their status in the outbox.
    /// </summary>
    private async Task PublishMessagesAsync(
        IOutboxService outboxService,
        List<OutboxMessage> messages,
        CancellationToken cancellationToken)
    {
        if (_producer == null)
        {
            _logger.LogError("Producer not initialized");
            return;
        }

        var publishTasks = new List<Task>(messages.Count);

        foreach (var message in messages)
        {
            try
            {
                // Final safety check
                if (string.IsNullOrWhiteSpace(message.EventType))
                {
                    _logger.LogError(
                        "Message {MessageId} has null EventType despite filtering. Skipping",
                        message.Id);
                    
                    await outboxService.MarkAsFailedAsync(
                        message.Id,
                        "EventType became null after filtering",
                        MaxRetryCount,
                        cancellationToken);
                    continue;
                }

                await outboxService.MarkAsProcessingAsync(message.Id, cancellationToken);

                var topicName = Kafka.KafkaTopicNameHelper.Sanitize(message.EventType);
                var kafkaMessage = CreateKafkaMessage(message);

                // Publish asynchronously and handle result in continuation
                var publishTask = _producer.ProduceAsync(topicName, kafkaMessage, cancellationToken)
                    .ContinueWith(
                        task => HandlePublishResultAsync(task, message, outboxService, topicName, cancellationToken),
                        cancellationToken);

                publishTasks.Add(publishTask.Unwrap());
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to publish message {MessageId} of type {EventType}",
                    message.Id,
                    message.EventType ?? "(null)");

                await MarkMessageAsFailedAsync(outboxService, message, ex.Message, cancellationToken);
            }
        }

        // Wait for all publish operations to complete
        await Task.WhenAll(publishTasks);
        
        // Flush to ensure all messages are sent
        _producer.Flush(cancellationToken);
    }

    /// <summary>
    /// Creates a Kafka message from an outbox message.
    /// </summary>
    private static Message<string, string> CreateKafkaMessage(OutboxMessage message)
    {
        return new Message<string, string>
        {
            Key = message.Id.ToString(),
            Value = message.Payload,
            Headers = new Headers
            {
                { "event-type", System.Text.Encoding.UTF8.GetBytes(message.EventType) },
                { "event-id", System.Text.Encoding.UTF8.GetBytes(message.Id.ToString()) }
            }
        };
    }

    /// <summary>
    /// Handles the result of a Kafka publish operation.
    /// </summary>
    private async Task HandlePublishResultAsync(
        Task<DeliveryResult<string, string>> task,
        OutboxMessage message,
        IOutboxService outboxService,
        string topicName,
        CancellationToken cancellationToken)
    {
        if (task.IsCompletedSuccessfully)
        {
            await outboxService.MarkAsCompletedAsync(message.Id, cancellationToken);

            _logger.LogInformation(
                "Published message {MessageId} of type {EventType} to topic {Topic} partition {Partition}",
                message.Id,
                message.EventType,
                topicName,
                task.Result.Partition.Value);
        }
        else if (task.IsFaulted)
        {
            var ex = task.Exception?.InnerException ?? task.Exception!;
            _logger.LogError(
                ex,
                "Failed to publish message {MessageId} of type {EventType}",
                message.Id,
                message.EventType);

            await MarkMessageAsFailedAsync(outboxService, message, ex.Message, cancellationToken);
        }
    }

    /// <summary>
    /// Marks a message as failed in the outbox.
    /// </summary>
    private async Task MarkMessageAsFailedAsync(
        IOutboxService outboxService,
        OutboxMessage message,
        string error,
        CancellationToken cancellationToken)
    {
        try
        {
            await outboxService.MarkAsFailedAsync(
                message.Id,
                error,
                message.RetryCount,
                cancellationToken);
        }
        catch (Exception markFailedEx)
        {
            _logger.LogError(
                markFailedEx,
                "Failed to mark message {MessageId} as failed",
                message.Id);
        }
    }

    /// <inheritdoc/>
    public override void Dispose()
    {
        _producer?.Dispose();
        base.Dispose();
    }
}
