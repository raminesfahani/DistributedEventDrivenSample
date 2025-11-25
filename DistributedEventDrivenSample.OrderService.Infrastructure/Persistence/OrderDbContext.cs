using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.OrderService.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace DistributedEventDrivenSample.OrderService.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext for Order Service
/// </summary>
public class OrderDbContext : DbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderDbContext).Assembly);
    }
}
