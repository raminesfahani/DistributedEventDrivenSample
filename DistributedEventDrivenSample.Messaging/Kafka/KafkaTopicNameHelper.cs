namespace DistributedEventDrivenSample.Messaging.Kafka;

/// <summary>
/// Helper class for Kafka topic name operations
/// </summary>
public static class KafkaTopicNameHelper
{
    /// <summary>
    /// Sanitizes a topic name to be Kafka-compliant
    /// - Replaces dots with hyphens
    /// - Converts to lowercase (optional, but recommended)
    /// - Removes invalid characters
    /// </summary>
    public static string Sanitize(string topicName)
    {
        if (string.IsNullOrWhiteSpace(topicName))
        {
            throw new ArgumentException("Topic name cannot be null or whitespace", nameof(topicName));
        }

        // Replace dots with hyphens (Kafka KRaft mode doesn't like dots)
        var sanitized = topicName.Replace(".", "-");
        
        // Remove any other invalid characters (keep alphanumeric, hyphen, underscore)
        sanitized = new string(sanitized.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        
        // Kafka topic names are case-sensitive but lowercase is recommended
        // Keep original case to maintain event type matching
        
        return sanitized;
    }

    /// <summary>
    /// Gets a sanitized DLQ topic name
    /// </summary>
    public static string GetDlqTopicName(string originalTopic)
    {
        return $"{Sanitize(originalTopic)}-dlq";
    }
}
