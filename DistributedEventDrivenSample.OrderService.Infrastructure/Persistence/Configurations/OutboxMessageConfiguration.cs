using DistributedEventDrivenSample.Messaging.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistributedEventDrivenSample.OrderService.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for OutboxMessage entity
/// </summary>
public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(o => o.EventType)
            .HasColumnName("event_type")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(o => o.Payload)
            .HasColumnName("payload")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(o => o.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(o => o.ProcessedAt)
            .HasColumnName("processed_at");

        builder.Property(o => o.Status)
            .HasColumnName("status")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(o => o.RetryCount)
            .HasColumnName("retry_count")
            .IsRequired();

        builder.Property(o => o.Error)
            .HasColumnName("error")
            .HasColumnType("text");

        builder.Property(o => o.NextRetryAt)
            .HasColumnName("next_retry_at");

        // Indexes
        builder.HasIndex(o => new { o.Status, o.NextRetryAt })
            .HasDatabaseName("idx_outbox_status_retry");

        builder.HasIndex(o => o.CreatedAt)
            .HasDatabaseName("idx_outbox_created_at");
    }
}
