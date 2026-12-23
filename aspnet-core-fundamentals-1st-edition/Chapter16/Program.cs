using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using Serilog;
using Serilog.Context;
using Serilog.Events;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<OrderMetrics>();
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing =>
    {
        tracing
            .SetResourceBuilder(ResourceBuilder.CreateDefault()
                .AddService("OrderProcessingApi"))
            .AddAspNetCoreInstrumentation(options =>
                options.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health"))
            .AddHttpClientInstrumentation()
            .AddEntityFrameworkCoreInstrumentation()
            .AddOtlpExporter(options =>
                options.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"]!));
    })
    .WithMetrics(metrics =>
    {
        metrics
            .SetResourceBuilder(ResourceBuilder.CreateDefault()
                .AddService("OrderProcessingApi"))
            .AddMeter("OrderProcessing.Api")
            .AddAspNetCoreInstrumentation()
            .AddOtlpExporter(options =>
                options.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"]!));
    });

builder.Services.AddControllers();

var app = builder.Build();
app.UseMiddleware<CorrelationIdMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResultStatusCodes =
    {
        [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable
    }
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.Run();

public class CorrelationIdMiddleware(RequestDelegate next)
{
    private const string HeaderKey = "X-Correlation-ID";
    private const string ItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderKey].FirstOrDefault()
            ?? Activity.Current?.TraceId.ToString()
            ?? Guid.NewGuid().ToString();

        context.Response.Headers[HeaderKey] = correlationId;
        context.Items[ItemKey] = correlationId;

        if (Activity.Current != null)
        {
            Activity.Current.AddBaggage("correlation.id", correlationId);
        }

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}

public class DatabaseHealthCheck : IHealthCheck
{
    private readonly OrderDbContext _dbContext;

    public DatabaseHealthCheck(OrderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        try
        {
            await _dbContext.Database.ExecuteSqlRawAsync("SELECT 1", cts.Token);
            return HealthCheckResult.Healthy();
        }
        catch (Exception) when (cts.IsCancellationRequested)
        {
            // SqlClient throws SqlException for a canceled command,
            // not OperationCanceledException
            return HealthCheckResult.Degraded("Database response slow");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database unavailable", ex);
        }
    }
}

public class OrderMetrics : IDisposable
{
    private readonly Meter _meter;
    private readonly Counter<long> _orderCounter;

    public OrderMetrics()
    {
        _meter = new Meter("OrderProcessing.Api", "1.0.0");
        _orderCounter = _meter.CreateCounter<long>("orders.created");
    }

    public void RecordOrder(string region)
    {
        _orderCounter.Add(1, new KeyValuePair<string, object?>("region", region));
    }

    public void Dispose()
    {
        _meter?.Dispose();
    }
}

[ApiController]
public class OrderController : ControllerBase
{
    private readonly OrderMetrics _metrics;
    private readonly ILogger<OrderController> _logger;

    public OrderController(OrderMetrics metrics, ILogger<OrderController> logger)
    {
        _metrics = metrics;
        _logger = logger;
    }

    [HttpPost("orders")]
    public IActionResult CreateOrder([FromBody] CreateOrderRequest request)
    {
        _logger.LogInformation("Processing order for {CustomerId}", request.CustomerId);
        _metrics.RecordOrder(request.Region);

        return Ok();
    }
}

public record CreateOrderRequest(string CustomerId, string Region);
