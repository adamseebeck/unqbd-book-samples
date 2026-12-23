using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Configure ProblemDetails with custom extensions
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance =
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";

        var correlationId = context.HttpContext.Items["CorrelationId"]?.ToString();
        if (!string.IsNullOrEmpty(correlationId))
        {
            context.ProblemDetails.Extensions["correlationId"] = correlationId;
        }

        if (context.HttpContext.RequestServices
            .GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            context.ProblemDetails.Extensions["stackTrace"] =
                context.Exception?.StackTrace;
        }
    };
});

// Register custom middleware services
builder.Services.AddTransient<HealthCheckMiddleware>();
builder.Services.AddTransient<CorrelationIdMiddleware>();
builder.Services.AddTransient<RequestTimingMiddleware>();
builder.Services.AddTransient<DomainExceptionMiddleware>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);

var app = builder.Build();

// Health check branch (no auth, no logging overhead)
app.UseWhen(
    context => context.Request.Path == "/health",
    healthApp =>
    {
        healthApp.UseMiddleware<HealthCheckMiddleware>();
    });

// These two come first, so the log shows the final status code
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestTimingMiddleware>();

// Exception handling wraps everything below.
// A malformed request is a client error, so it keeps status 400.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException error
        ? error.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();

// Security and infrastructure
app.UseHttpsRedirection();

// Converts domain exceptions to 400 and 404 responses
app.UseMiddleware<DomainExceptionMiddleware>();

// Routing and endpoints
app.UseRouting();

app.MapGet("/api/products/{id:int}", (int id) =>
{
    if (id <= 0)
    {
        throw new ValidationException("Product ID must be positive");
    }

    if (id > 1000)
    {
        throw new NotFoundException($"Product {id} not found");
    }

    return Results.Ok(new { Id = id, Name = "Sample Product", Price = 29.99m });
});

app.MapPost("/api/orders", async (OrderRequest request, ILogger<Program> logger) =>
{
    logger.LogInformation("Processing order for {Customer}", request.CustomerName);

    // Simulate processing
    await Task.Delay(100);

    return Results.Created($"/api/orders/{Guid.NewGuid()}", request);
});

app.Run();

// Supporting types
public class HealthCheckMiddleware : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // Does not call next, so the rest of the pipeline is skipped
        await context.Response.WriteAsync("Healthy");
    }
}

public class CorrelationIdMiddleware : IMiddleware
{
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(ILogger<CorrelationIdMiddleware> logger)
    {
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault()
            ?? Guid.NewGuid().ToString();

        context.Items["CorrelationId"] = correlationId;

        // The exception handler clears headers, so set this one last
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Correlation-ID"] = correlationId;
            return Task.CompletedTask;
        });

        using (_logger.BeginScope(
            new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await next(context);
        }
    }
}

public class RequestTimingMiddleware : IMiddleware
{
    private readonly ILogger<RequestTimingMiddleware> _logger;
    private readonly TimeProvider _timeProvider;

    public RequestTimingMiddleware(
        ILogger<RequestTimingMiddleware> logger,
        TimeProvider timeProvider)
    {
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "Request started: {Method} {Path}",
            context.Request.Method,
            context.Request.Path);

        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation(
                "Request completed: {Method} {Path} in {Duration}ms - Status {Status}",
                context.Request.Method,
                context.Request.Path,
                stopwatch.ElapsedMilliseconds,
                context.Response.StatusCode);
        }
    }
}

public class DomainExceptionMiddleware : IMiddleware
{
    private readonly IProblemDetailsService _problemDetailsService;

    public DomainExceptionMiddleware(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            await HandleExceptionAsync(context, ex, StatusCodes.Status400BadRequest,
                "Validation Error", "https://api.example.com/errors/validation");
        }
        catch (NotFoundException ex)
        {
            await HandleExceptionAsync(context, ex, StatusCodes.Status404NotFound,
                "Resource Not Found", "https://api.example.com/errors/not-found");
        }
    }

    private async Task HandleExceptionAsync(
        HttpContext context,
        Exception exception,
        int statusCode,
        string title,
        string type)
    {
        context.Response.StatusCode = statusCode;

        // WriteAsync throws if the client accepts only XML, for example
        await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Title = title,
                Detail = exception.Message,
                Status = statusCode,
                Type = type,
                Instance = $"{context.Request.Method} {context.Request.Path}"
            }
        });
    }
}

public class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

public record OrderRequest(string CustomerName, decimal Total);
