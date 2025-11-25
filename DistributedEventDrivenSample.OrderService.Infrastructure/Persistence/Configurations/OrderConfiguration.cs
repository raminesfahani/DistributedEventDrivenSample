using DistributedEventDrivenSample.OrderService.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistributedEventDrivenSample.OrderService.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for Order entity
/// </summary>
public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(o => o.CustomerId)
            .HasColumnName("customer_id")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(o => o.Status)
            .HasColumnName("status")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(o => o.TotalAmount)
            .HasColumnName("total_amount")
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(o => o.PaymentStatus)
            .HasColumnName("payment_status")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(o => o.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(o => o.UpdatedAt)
            .HasColumnName("updated_at");

        // Configure owned collection for OrderItems
        builder.OwnsMany(o => o.Items, items =>
        {
            items.ToTable("order_items");

            items.WithOwner().HasForeignKey("OrderId");

            items.Property<Guid>("Id")
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            items.HasKey("Id");

            items.Property(i => i.ProductId)
                .HasColumnName("product_id")
                .HasMaxLength(100)
                .IsRequired();

            items.Property(i => i.ProductName)
                .HasColumnName("product_name")
                .HasMaxLength(200)
                .IsRequired();

            items.Property(i => i.Quantity)
                .HasColumnName("quantity")
                .IsRequired();

            items.Property(i => i.UnitPrice)
                .HasColumnName("unit_price")
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            items.Property<Guid>("OrderId")
                .HasColumnName("order_id")
                .IsRequired();
        });

        // Ignore domain events collection
        builder.Ignore(o => o.DomainEvents);

        // Indexes
        builder.HasIndex(o => o.CustomerId)
            .HasDatabaseName("idx_orders_customer_id");

        builder.HasIndex(o => o.Status)
            .HasDatabaseName("idx_orders_status");

        builder.HasIndex(o => o.CreatedAt)
            .HasDatabaseName("idx_orders_created_at");
    }
}
