using System.IO.Compression;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

var builder = WebApplication.CreateBuilder(args);

// Configure distributed cache
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "ECommerce_";
});

// Configure output caching
builder.Services.AddOutputCache(options =>
{
    options.DefaultExpirationTimeSpan = TimeSpan.FromMinutes(5);
    options.SizeLimit = 50 * 1024 * 1024;
});

// Configure rate limiting with per-user partitions
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("authenticated-user", context =>
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? context.Connection.RemoteIpAddress?.ToString()
            ?? "anonymous";

        return RateLimitPartition.GetSlidingWindowLimiter(userId, _ =>
            new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 4,
                QueueLimit = 2
            });
    });

    options.AddFixedWindowLimiter("public", options =>
    {
        options.PermitLimit = 30;
        options.Window = TimeSpan.FromMinutes(1);
    });

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = 429;
        await context.HttpContext.Response.WriteAsync("Too many requests.", token);
    };
});

// Configure response compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.Optimal;
});

// By default Polly reacts only to exceptions, so say which responses count as failures
var shouldHandle = new PredicateBuilder<HttpResponseMessage>()
    .Handle<HttpRequestException>()
    .Handle<TimeoutRejectedException>()
    .HandleResult(response => (int)response.StatusCode >= 500);

// Configure Polly resilience pipeline
builder.Services.AddResiliencePipeline<string, HttpResponseMessage>("inventory-api", b =>
{
    b.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
    {
        ShouldHandle = shouldHandle,
        MaxRetryAttempts = 3,
        Delay = TimeSpan.FromSeconds(1),
        BackoffType = DelayBackoffType.Exponential
    })
    .AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
    {
        ShouldHandle = shouldHandle,
        FailureRatio = 0.5,
        SamplingDuration = TimeSpan.FromSeconds(30),
        MinimumThroughput = 5,
        BreakDuration = TimeSpan.FromSeconds(30)
    })
    .AddTimeout(TimeSpan.FromSeconds(10));
});

// Sign-in, for the per-user limit and the protected endpoint (Chapter 8)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
builder.Services.AddAuthorization();

// Configure the database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register application services
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddHttpClient<IInventoryService, InventoryService>(client =>
    client.BaseAddress = new Uri(builder.Configuration["InventoryApi:BaseAddress"]!));

var app = builder.Build();

// Configure middleware pipeline
app.UseResponseCompression();
app.UseAuthentication();
app.UseRateLimiter(); // After authentication, so the limit can use the user ID
app.UseAuthorization();
app.UseOutputCache();

if (app.Environment.IsDevelopment())
{
    // Signs in without a password so you can try the endpoints.
    // Use the Chapter 8 login in a real application.
    app.MapPost("/dev/login/{userId}", (string userId) => Results.SignIn(
        new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Name, userId),
                new Claim(ClaimTypes.Role, userId == "alice" ? "Admin" : "Customer")],
            CookieAuthenticationDefaults.AuthenticationScheme))));
}

// Endpoints
app.MapGet("/api/products/{id:int}", async (
    int id,
    IProductService service,
    CancellationToken ct) =>
{
    var product = await service.GetByIdAsync(id, ct);
    return product is null ? Results.NotFound() : Results.Ok(product);
})
.RequireRateLimiting("authenticated-user")
.CacheOutput(policy => policy.Expire(TimeSpan.FromSeconds(30)).Tag("products")); // Short, so an unknown stock level (shown as 0) does not stay long

app.MapPost("/api/products", async (
    Product product,
    IProductService service,
    IOutputCacheStore cache,
    CancellationToken ct) =>
{
    try
    {
        var created = await service.CreateAsync(product, ct);
        await cache.EvictByTagAsync("products", ct);
        return Results.Created($"/api/products/{created.Id}", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.RequireRateLimiting("authenticated-user")
.RequireAuthorization(policy => policy.RequireRole("Admin"));

app.Run();
