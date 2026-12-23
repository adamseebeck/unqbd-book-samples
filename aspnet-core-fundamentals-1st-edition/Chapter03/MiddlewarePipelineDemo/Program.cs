var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance =
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";

        context.ProblemDetails.Extensions["correlationId"] =
            context.HttpContext.Items["CorrelationId"]?.ToString();

        var env = context.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>();
        if (env.IsDevelopment())
        {
            context.ProblemDetails.Extensions["stackTrace"] =
                context.Exception?.StackTrace;
        }
    };
});
builder.Services.AddControllers();
builder.Services.AddAntiforgery();

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddTransient<RequestTimingMiddleware>();
builder.Services.AddTransient<DomainExceptionMiddleware>();
builder.Services.AddTransient<HealthCheckMiddleware>();
builder.Services.AddTransient<ApiKeyValidationMiddleware>();

var app = builder.Build();

// Correlation ID (Step 2)
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault()
        ?? Guid.NewGuid().ToString();

    context.Items["CorrelationId"] = correlationId;

    // The exception handler clears the headers, so set this one last
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Correlation-ID"] = correlationId;
        return Task.CompletedTask;
    });

    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    using (logger.BeginScope(new Dictionary<string, object>
    {
        ["CorrelationId"] = correlationId
    }))
    {
        await next();
    }
});

// 1. Exception handling must wrap everything to catch all errors
app.UseExceptionHandler();
app.UseStatusCodePages();

// 2. HTTPS redirection before routing ensures secure URLs
app.UseHttpsRedirection();

// 3. Static files before authentication allows anonymous access to public assets
app.UseStaticFiles();

// 4. Routing establishes endpoint candidates
app.UseRouting();

// Health checks bypass authentication and logging overhead
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/health"),
    healthApp =>
    {
        healthApp.UseMiddleware<HealthCheckMiddleware>();
    });

// API-specific middleware only applies to /api routes
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api"),
    apiApp =>
    {
        apiApp.UseMiddleware<ApiKeyValidationMiddleware>();
        apiApp.UseMiddleware<RequestTimingMiddleware>();
    });

// 5. Authentication establishes identity before authorization checks
app.UseAuthentication();

// 6. Authorization evaluates access policies
app.UseAuthorization();

// 7. Antiforgery for form submissions (if using MVC/Razor Pages)
app.UseAntiforgery();

// 8. Converts domain exceptions to 400 and 404 responses.
// It comes after the timing middleware, so the log shows the final status code.
app.UseMiddleware<DomainExceptionMiddleware>();

// 9. Endpoints execute last
app.MapControllers();
app.MapGet("/", () => "Hello World");

// An endpoint under /api, to try the API key check and a domain exception
app.MapGet("/api/items/{id:int}", (int id) => id > 0
    ? Results.Ok(new { Id = id })
    : throw new ValidationException("Item ID must be positive"));

app.Run();
