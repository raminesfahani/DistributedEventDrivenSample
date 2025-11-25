using DistributedEventDrivenSample.ServiceDefaults;
using DistributedEventDrivenSample.Web;
using DistributedEventDrivenSample.Web.Components;
using DistributedEventDrivenSample.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations
builder.AddServiceDefaults();
builder.AddRedisOutputCache("cache");

// Add Razor Components with interactive server rendering
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add memory cache for HTTP response caching
builder.Services.AddMemoryCache();

// Register HTTP clients for microservices communication
builder.Services.AddHttpClient<WeatherApiClient>(client =>
{
    // This URL uses "https+http://" to indicate HTTPS is preferred over HTTP.
    // Learn more about service discovery scheme resolution at https://aka.ms/dotnet/sdschemes.
    client.BaseAddress = new Uri("https+http://apiservice");
});

builder.Services.AddHttpClient<OrderServiceClient>(client =>
{
    client.BaseAddress = new Uri("https+http://orderservice");
});

builder.Services.AddHttpClient<PaymentServiceClient>(client =>
{
    client.BaseAddress = new Uri("https+http://paymentservice");
});

// Register SignalR service for real-time updates
builder.Services.AddSingleton<OrderSignalRService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();
app.UseOutputCache();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapDefaultEndpoints();

// Initialize SignalR connection
var signalRService = app.Services.GetRequiredService<OrderSignalRService>();
await signalRService.StartAsync();

app.Run();
