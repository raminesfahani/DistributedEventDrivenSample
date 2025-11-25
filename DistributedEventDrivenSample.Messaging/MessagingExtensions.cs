using DistributedEventDrivenSample.Messaging.Abstractions;
using DistributedEventDrivenSample.Messaging.Kafka;
using DistributedEventDrivenSample.Messaging.Outbox;
using DistributedEventDrivenSample.SharedKernel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DistributedEventDrivenSample.Messaging;

/// <summary>
/// Extension methods for configuring messaging services
/// </summary>
public static class MessagingExtensions
{
    public static IServiceCollection AddMessaging(
        this IServiceCollection services,
        Action<MessagingOptions>? configureOptions = null)
    {
        var options = new MessagingOptions();
        configureOptions?.Invoke(options);

        // Register outbox services
        services.AddScoped<IOutboxService, OutboxService>();
        services.AddHostedService<OutboxProcessor>();

        // Register Kafka services
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
        
        // Register event handler registry
        services.AddSingleton<IEventHandlerRegistry, EventHandlerRegistry>();
        
        // Register registry initializer
        services.AddHostedService<EventHandlerRegistryInitializer>();

        return services;
    }

    public static IServiceCollection AddKafkaConsumer(
        this IServiceCollection services,
        string[] topics,
        string groupId)
    {
        services.AddHostedService(sp =>
            new KafkaEventConsumer(
                sp.GetRequiredService<IServiceScopeFactory>(),
                sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>(),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<KafkaEventConsumer>>(),
                topics,
                groupId));

        return services;
    }

    /// <summary>
    /// Register an event handler for a specific integration event
    /// </summary>
    public static IServiceCollection AddEventHandler<TEvent, THandler>(
        this IServiceCollection services)
        where TEvent : IIntegrationEvent
        where THandler : class, IEventHandler<TEvent>
    {
        // Register the handler
        services.AddScoped<THandler>();

        // Register configuration for the registry
        services.AddSingleton<IConfigureEventHandlerRegistry>(new ConfigureEventHandlerRegistry<TEvent, THandler>());

        return services;
    }
}

public class MessagingOptions
{
    public string BootstrapServers { get; set; } = "localhost:9092";
    public int OutboxBatchSize { get; set; } = 50;
    public TimeSpan OutboxProcessingInterval { get; set; } = TimeSpan.FromSeconds(5);
    public int MaxRetries { get; set; } = 5;
}

// Helper interface for configuring the registry
internal interface IConfigureEventHandlerRegistry
{
    void Configure(IEventHandlerRegistry registry);
}

internal class ConfigureEventHandlerRegistry<TEvent, THandler> : IConfigureEventHandlerRegistry
    where TEvent : IIntegrationEvent
    where THandler : IEventHandler<TEvent>
{
    public void Configure(IEventHandlerRegistry registry)
    {
        registry.Register<TEvent, THandler>();
    }
}

// Hosted service to initialize the registry
internal class EventHandlerRegistryInitializer : IHostedService
{
    private readonly IEventHandlerRegistry _registry;
    private readonly IEnumerable<IConfigureEventHandlerRegistry> _configurators;

    public EventHandlerRegistryInitializer(
        IEventHandlerRegistry registry,
        IEnumerable<IConfigureEventHandlerRegistry> configurators)
    {
        _registry = registry;
        _configurators = configurators;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var configurator in _configurators)
        {
            configurator.Configure(_registry);
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
