using System.Collections.Concurrent;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApiVersioning(options => options.ApiVersionReader = new UrlSegmentApiVersionReader())
    .AddMvc();
builder.Services.AddAuthentication("Bearer").AddJwtBearer();
builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();
builder.Services.AddSingleton<IOrderService, InMemoryOrderService>();

builder.Services.Configure<ExternalShipmentServiceOptions>(
    builder.Configuration.GetSection(ExternalShipmentServiceOptions.SectionName));

builder.Services.AddSingleton<IFulfillmentJobQueue, ChannelFulfillmentJobQueue>();

builder.Services.AddHttpClient<IExternalShipmentService, ExternalShipmentService>()
    .ConfigureHttpClient((sp, client) =>
    {
        var opts = sp.GetRequiredService<IOptions<ExternalShipmentServiceOptions>>().Value;
        client.BaseAddress = new Uri(opts.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
        client.DefaultRequestHeaders.Add("X-API-Key", opts.ApiKey);
    })
    .AddPolicyHandler(HttpPolicyExtensions.HandleTransientHttpError()
        .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))))
    .AddPolicyHandler(HttpPolicyExtensions.HandleTransientHttpError()
        .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)));

builder.Services.Configure<HostOptions>(options =>
    options.ShutdownTimeout = TimeSpan.FromSeconds(60));

builder.Services.AddHostedService<FulfillmentProcessorBackgroundService>();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    // Stand-in for the shipment provider: one shipment for each key
    var shipments = new ConcurrentDictionary<string, ShipmentConfirmation>();
    app.MapPost("/api/shipments", ([FromHeader(Name = "Idempotency-Key")] string key) =>
        shipments.GetOrAdd(key, _ => new ShipmentConfirmation(
            Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, "TRACK-1001")));
}

app.Run();
