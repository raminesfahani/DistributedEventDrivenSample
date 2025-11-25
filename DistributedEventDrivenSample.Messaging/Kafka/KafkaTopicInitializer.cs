using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DistributedEventDrivenSample.Messaging.Kafka;

/// <summary>
/// Helper service to ensure Kafka topics exist before consumers subscribe
/// </summary>
public class KafkaTopicInitializer
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<KafkaTopicInitializer> _logger;

    public KafkaTopicInitializer(IConfiguration configuration, ILogger<KafkaTopicInitializer> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task EnsureTopicsExistAsync(string[] topics, CancellationToken cancellationToken = default)
    {
        var bootstrapServers = _configuration.GetConnectionString("kafka")
                               ?? _configuration["Kafka:BootstrapServers"]
                               ?? "localhost:9092";

        _logger.LogInformation("Ensuring Kafka topics exist at {BootstrapServers}", bootstrapServers);

        var adminConfig = new AdminClientConfig
        {
            BootstrapServers = bootstrapServers
        };

        using var adminClient = new AdminClientBuilder(adminConfig).Build();

        try
        {
            // Get existing topics
            var metadata = adminClient.GetMetadata(TimeSpan.FromSeconds(10));
            var existingTopics = metadata.Topics.Select(t => t.Topic).ToHashSet();

            // Create missing topics
            var topicsToCreate = topics.Where(t => !existingTopics.Contains(t)).ToList();

            if (topicsToCreate.Any())
            {
                _logger.LogInformation("Creating {Count} Kafka topics: {Topics}", 
                    topicsToCreate.Count, 
                    string.Join(", ", topicsToCreate));

                var topicSpecifications = topicsToCreate.Select(topic => new TopicSpecification
                {
                    Name = topic,
                    NumPartitions = 3,
                    ReplicationFactor = 1 // Use 1 for development, 3+ for production
                }).ToList();

                await adminClient.CreateTopicsAsync(topicSpecifications);

                _logger.LogInformation("Successfully created {Count} Kafka topics", topicsToCreate.Count);
            }
            else
            {
                _logger.LogInformation("All required Kafka topics already exist");
            }
        }
        catch (CreateTopicsException ex)
        {
            // Log but don't fail - topics might already exist
            _logger.LogWarning("Some topics may already exist: {Error}", ex.Message);
            
            foreach (var result in ex.Results.Where(r => r.Error.Code != ErrorCode.TopicAlreadyExists))
            {
                _logger.LogError("Failed to create topic {Topic}: {Error}", result.Topic, result.Error.Reason);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ensuring Kafka topics exist");
            throw;
        }
    }
}
