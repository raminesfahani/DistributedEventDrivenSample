using Confluent.Kafka;
using DistributedEventDrivenSample.Messaging.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text;

namespace DistributedEventDrivenSample.Messaging.Kafka;

/// <summary>
/// Background service for consuming events from Kafka and dispatching to handlers.
/// Optimized for reduced allocations and improved header parsing performance.
/// </summary>
public sealed class KafkaEventConsumer : BackgroundService
{
    private static readonly Encoding Utf8 = Encoding.UTF8;
    
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<KafkaEventConsumer> _logger;
    private readonly string[] _topics;
    private readonly string[] _sanitizedTopics;
    private readonly string _groupId;
    
    private IConsumer<string, string>? _consumer;
    private IProducer<string, string>? _dlqProducer;

    /// <summary>
    /// Initializes a new instance of the <see cref="KafkaEventConsumer"/> class.
    /// </summary>
    public KafkaEventConsumer(
        IServiceScopeFactory serviceScopeFactory,
        IConfiguration configuration,
        ILogger<KafkaEventConsumer> logger,
        string[] topics,
        string groupId)
    {
        _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _topics = topics ?? throw new ArgumentNullException(nameof(topics));
        _groupId = groupId ?? throw new ArgumentNullException(nameof(groupId));
        
        _sanitizedTopics = topics.Select(KafkaTopicNameHelper.Sanitize).ToArray();
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var bootstrapServers = _configuration.GetConnectionString("kafka") 
                               ?? _configuration["Kafka:BootstrapServers"] 
                               ?? "localhost:9092";

        _logger.LogInformation("Connecting to Kafka at: {BootstrapServers}", bootstrapServers);

        // Ensure topics exist before subscribing
        await EnsureTopicsExistAsync(stoppingToken);

        // Configure and build consumer
        var config = new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = _groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            MaxPollIntervalMs = 300000,
            SessionTimeoutMs = 30000,
            FetchMinBytes = 1024, // Fetch at least 1KB
            FetchWaitMaxMs = 100, // Wait up to 100ms for min bytes
            AllowAutoCreateTopics = true
        };

        _consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, e) => _logger.LogError("Kafka error: {Reason}", e.Reason))
            .Build();

        _consumer.Subscribe(_sanitizedTopics);

        // Initialize DLQ producer
        InitializeDlqProducer(bootstrapServers);

        _logger.LogInformation(
            "Kafka consumer started for group {GroupId} subscribing to topics: {Topics}",
            _groupId,
            string.Join(", ", _sanitizedTopics));

        try
        {
            await ConsumeMessagesAsync(stoppingToken);
        }
        finally
        {
            _consumer.Close();
            _dlqProducer?.Dispose();
            _logger.LogInformation("Kafka consumer stopped");
        }
    }

    /// <summary>
    /// Ensures required topics exist before consumption starts.
    /// </summary>
    private async Task EnsureTopicsExistAsync(CancellationToken stoppingToken)
    {
        try
        {
            var topicInitializer = new KafkaTopicInitializer(
                _configuration, 
                _serviceScopeFactory.CreateScope().ServiceProvider.GetRequiredService<ILogger<KafkaTopicInitializer>>());
            
            await topicInitializer.EnsureTopicsExistAsync(_sanitizedTopics, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not initialize topics, will retry on first consume");
        }
    }

    /// <summary>
    /// Initializes the dead letter queue producer.
    /// </summary>
    private void InitializeDlqProducer(string bootstrapServers)
    {
        var producerConfig = new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            LingerMs = 100,
            BatchSize = 16384
        };

        _dlqProducer = new ProducerBuilder<string, string>(producerConfig).Build();
    }

    /// <summary>
    /// Main message consumption loop.
    /// </summary>
    private async Task ConsumeMessagesAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var consumeResult = _consumer!.Consume(stoppingToken);

                if (consumeResult?.Message != null)
                {
                    await ProcessMessageAsync(consumeResult, stoppingToken);
                    _consumer.Commit(consumeResult);
                }
            }
            catch (ConsumeException ex) when (ex.Error.Code == ErrorCode.UnknownTopicOrPart)
            {
                _logger.LogWarning("Topic not yet available, waiting 5 seconds before retry...");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Error consuming message");
                
                if (ex.ConsumerRecord != null)
                {
                    var key = ex.ConsumerRecord.Message.Key != null 
                        ? Utf8.GetString(ex.ConsumerRecord.Message.Key) 
                        : string.Empty;
                    var value = ex.ConsumerRecord.Message.Value != null 
                        ? Utf8.GetString(ex.ConsumerRecord.Message.Value) 
                        : string.Empty;
                        
                    await HandleDeadLetterAsync(
                        ex.ConsumerRecord.Topic, 
                        ex.ConsumerRecord.Partition.Value, 
                        ex.ConsumerRecord.Offset.Value, 
                        key, 
                        value, 
                        ex.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in consumer loop");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    /// <summary>
    /// Processes a single message from Kafka.
    /// </summary>
    private async Task ProcessMessageAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
    {
        // Optimized header parsing - direct access instead of LINQ
        string? eventType = null;
        if (result.Message.Headers != null)
        {
            foreach (var header in result.Message.Headers)
            {
                if (header.Key == "event-type")
                {
                    eventType = Utf8.GetString(header.GetValueBytes());
                    break;
                }
            }
        }
        
        eventType ??= result.Topic; // Fallback to topic name
        
        _logger.LogInformation(
            "Processing message from topic {Topic}, partition {Partition}, offset {Offset}, event type: {EventType}",
            result.Topic,
            result.Partition.Value,
            result.Offset.Value,
            eventType);

        // Create scope only when needed
        using var scope = _serviceScopeFactory.CreateScope();
        
        try
        {
            var registry = scope.ServiceProvider.GetService<IEventHandlerRegistry>();
            
            var handled = false;
            if (registry != null)
            {
                handled = await registry.HandleAsync(eventType, result.Message.Value, scope.ServiceProvider, cancellationToken);
            }
            
            if (handled)
            {
                _logger.LogInformation(
                    "Successfully processed message from topic {Topic}, offset {Offset}",
                    result.Topic,
                    result.Offset.Value);
            }
            else
            {
                _logger.LogWarning(
                    "No handler found for event type {EventType}. Message will be skipped",
                    eventType);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to process message from topic {Topic}, offset {Offset}",
                result.Topic,
                result.Offset.Value);
            
            throw;
        }
    }

    /// <summary>
    /// Moves a failed message to the dead letter queue.
    /// </summary>
    private async Task HandleDeadLetterAsync(
        string topic, 
        int partition, 
        long offset, 
        string key, 
        string value, 
        string error)
    {
        if (_dlqProducer == null)
        {
            _logger.LogError("DLQ producer not initialized");
            return;
        }

        try
        {
            var dlqTopic = KafkaTopicNameHelper.GetDlqTopicName(topic);
            var timestamp = DateTime.UtcNow.ToString("O");
            
            var headers = new Headers
            {
                { "dlq-error", Utf8.GetBytes(error) },
                { "dlq-timestamp", Utf8.GetBytes(timestamp) },
                { "original-topic", Utf8.GetBytes(topic) },
                { "original-partition", Utf8.GetBytes(partition.ToString()) },
                { "original-offset", Utf8.GetBytes(offset.ToString()) }
            };

            var dlqMessage = new Message<string, string>
            {
                Key = key,
                Value = value,
                Headers = headers
            };

            await _dlqProducer.ProduceAsync(dlqTopic, dlqMessage);

            _logger.LogWarning(
                "Message moved to dead letter queue {DLQTopic}. Original topic: {Topic}, offset: {Offset}",
                dlqTopic,
                topic,
                offset);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to move message to dead letter queue. Original topic: {Topic}, offset: {Offset}",
                topic,
                offset);
        }
    }

    /// <inheritdoc/>
    public override void Dispose()
    {
        _consumer?.Dispose();
        _dlqProducer?.Dispose();
        base.Dispose();
    }
}
