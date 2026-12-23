using System.IO.Compression;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

var builder = WebApplication.CreateBuilder(args);

// Sign-in (Chapter 8)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // This API has no sign-in page, so it answers 401 or 403 instead of redirecting
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IUserService, UserService>();

// Step 1: output caching
builder.Services.AddOutputCache(options =>
{
    options.DefaultExpirationTimeSpan = TimeSpan.FromMinutes(1);
    options.SizeLimit = 100 * 1024 * 1024; // 100 MB
    options.MaximumBodySize = 10 * 1024 * 1024; // 10 MB
});

// Step 2: distributed caching (in memory here, so the steps run without Redis)
builder.Services.AddDistributedMemoryCache();

// Step 3: rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 10;
    });

    options.AddSlidingWindowLimiter("sliding", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.SegmentsPerWindow = 4;
        opt.QueueLimit = 5;
    });

    options.AddTokenBucketLimiter("token", opt =>
    {
        opt.TokenLimit = 100;
        opt.ReplenishmentPeriod = TimeSpan.FromMinutes(1);
        opt.TokensPerPeriod = 50;
        opt.QueueLimit = 5;
    });

    options.AddConcurrencyLimiter("concurrent", opt =>
    {
        opt.PermitLimit = 100;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 50;
    });

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsync("Rate limit exceeded. Try again later.", token);
    };
});

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("per-user", context =>
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? context.Connection.RemoteIpAddress?.ToString()
            ?? "anonymous";

        return RateLimitPartition.GetFixedWindowLimiter(userId, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1)
        });
    });
});

// Step 4: response compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true; // WARNING: Only enable if you understand BREACH attack risks
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
        new[] { "application/json", "application/xml" });

    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.Optimal;
});

// Step 5: resilience
// By default Polly reacts only to exceptions, so say which responses count as failures
var shouldHandle = new PredicateBuilder<HttpResponseMessage>()
    .Handle<HttpRequestException>()
    .Handle<TimeoutRejectedException>()
    .HandleResult(response => (int)response.StatusCode >= 500);

var retryStrategy = new RetryStrategyOptions<HttpResponseMessage>
{
    ShouldHandle = shouldHandle,
    MaxRetryAttempts = 3,
    Delay = TimeSpan.FromSeconds(1),
    BackoffType = DelayBackoffType.Exponential,
    OnRetry = args =>
    {
        // Log retry attempt
        return ValueTask.CompletedTask;
    }
};

var circuitBreakerStrategy = new CircuitBreakerStrategyOptions<HttpResponseMessage>
{
    ShouldHandle = shouldHandle,
    FailureRatio = 0.5,
    SamplingDuration = TimeSpan.FromSeconds(10),
    MinimumThroughput = 10,
    BreakDuration = TimeSpan.FromSeconds(30),
    OnOpened = args =>
    {
        // Log circuit opened
        return ValueTask.CompletedTask;
    }
};

var timeoutStrategy = new TimeoutStrategyOptions
{
    Timeout = TimeSpan.FromSeconds(10)
};

// For calls that are safe to repeat, such as reading data
builder.Services.AddResiliencePipeline<string, HttpResponseMessage>("external-api", builder =>
{
    builder
        .AddRetry(retryStrategy)
        .AddCircuitBreaker(circuitBreakerStrategy)
        .AddTimeout(timeoutStrategy);
});

// For payments: no retry, because a payment that timed out may still have been taken
builder.Services.AddResiliencePipeline<string, HttpResponseMessage>("payment-api", builder =>
{
    builder
        .AddCircuitBreaker(circuitBreakerStrategy)
        .AddTimeout(timeoutStrategy);
});

builder.Services.AddHttpClient<PaymentGatewayService>(client =>
    client.BaseAddress = new Uri(builder.Configuration["PaymentApi:BaseAddress"]!));

var app = builder.Build();

app.UseResponseCompression();
app.UseAuthentication();
app.UseRateLimiter(); // After authentication, so limits can use the user ID
app.UseAuthorization();
app.UseOutputCache();

if (app.Environment.IsDevelopment())
{
    // Signs in without a password so you can try the endpoints.
    // Use the Chapter 8 login in a real application.
    app.MapPost("/dev/login/{userId}", (string userId) => Results.SignIn(
        new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Name, userId)],
            CookieAuthenticationDefaults.AuthenticationScheme))));
}

app.MapGet("/api/user/profile", async (ClaimsPrincipal user, IUserService service) =>
{
    var profile = await service.GetProfileAsync(user.Identity?.Name);
    return Results.Ok(profile);
})
.RequireAuthorization()
.CacheOutput(new PerUserCachePolicy());

app.MapGet("/api/public/data", () => Results.Ok())
    .RequireRateLimiting("fixed");

app.MapGet("/api/user/limited", (ClaimsPrincipal user) => Results.Ok(user.Identity?.Name))
    .RequireRateLimiting("per-user");

app.MapPost("/api/checkout/{orderNumber}", async (string orderNumber, PaymentGatewayService payments) =>
{
    // A real shop loads the order here and checks that it belongs to the signed-in user.
    // The amount comes from that order, never from the caller.
    var request = new PaymentRequest(orderNumber, 49.50m);

    try
    {
        return Results.Ok(await payments.ProcessPaymentAsync(request));
    }
    catch (TimeoutRejectedException)
    {
        // The payment may still have gone through: check with the provider before trying again
        return Results.Json(new { error = "Payment status unknown" }, statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (HttpRequestException ex) when ((int?)ex.StatusCode is 400 or 402 or 422)
    {
        // The provider refused the payment, for example a declined card: nothing was charged
        return Results.Json(new { error = "Payment refused" }, statusCode: StatusCodes.Status422UnprocessableEntity);
    }
    catch (HttpRequestException)
    {
        // A server error or a lost connection: the payment may have gone through here too
        return Results.Json(new { error = "Payment status unknown" }, statusCode: StatusCodes.Status502BadGateway);
    }
    catch (BrokenCircuitException)
    {
        return Results.Json(new { error = "Payments are unavailable. Try again later." }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization();

app.Run();
