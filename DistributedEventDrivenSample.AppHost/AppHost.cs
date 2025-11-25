var builder = DistributedApplication.CreateBuilder(args);

// Infrastructure
var postgres = builder.AddPostgres("postgres")
                        .WithDataVolume()
                        .WithPgAdmin();

var orderDb = postgres.AddDatabase("orderdb");
var paymentDb = postgres.AddDatabase("paymentdb");

var kafka = builder.AddKafka("kafka")
                    .WithDataVolume()
                    .WithKafkaUI();

var cache = builder.AddRedis("cache");

// Microservices
var orderService = builder.AddProject<Projects.DistributedEventDrivenSample_OrderService_API>("orderservice")
    .WithReference(orderDb)
    .WaitFor(orderDb)
    .WithReference(kafka)
    .WaitFor(kafka)
    .WithHttpHealthCheck("/health");

var paymentService = builder.AddProject<Projects.DistributedEventDrivenSample_PaymentService_API>("paymentservice")
    .WithReference(paymentDb)
    .WaitFor(paymentDb)
    .WithReference(kafka)
    .WaitFor(kafka)
    .WithHttpHealthCheck("/health");

// Web Frontend
builder.AddProject<Projects.DistributedEventDrivenSample_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(orderService)
    .WaitFor(orderService)
    .WithReference(paymentService)
    .WaitFor(paymentService);

builder.Build().Run();
