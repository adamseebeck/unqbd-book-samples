// Program.cs
using System.Threading.RateLimiting;
using Azure.Identity;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsProduction())
{
    builder.Configuration.AddAzureKeyVault(
        new Uri($"https://{builder.Configuration["KeyVaultName"]}.vault.azure.net/"),
        new DefaultAzureCredential());
}

builder.Services.AddDbContext<WarehouseDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("WarehouseDb"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null)));

builder.Services.AddAuthentication("Bearer").AddJwtBearer();
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IStockRepository, StockRepository>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddSingleton<IFulfillmentJobQueue, ChannelFulfillmentJobQueue>();

builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("ProductCatalog", ProductCachePolicy.Apply);
    options.DefaultExpirationTimeSpan = TimeSpan.FromMinutes(1);
});

builder.Services.AddRateLimiter(options =>
{
    var rateOptions = builder.Configuration
        .GetSection("RateLimiting")
        .Get<RateLimitOptions>() ?? new RateLimitOptions();

    options.AddPolicy("OrderCreation", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            ip,
            _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromSeconds(rateOptions.OrderWindowSeconds),
                PermitLimit = rateOptions.OrderMaxRequests,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 2
            });
    });

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsync(
            "Rate limit exceeded. Please try again later.", token);
    };
});

builder.Services.AddHealthChecks()
    .AddCheck<SqlServerHealthCheck>("sql-server")
    .AddCheck<BackgroundQueueHealthCheck>("fulfillment-queue");

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseOutputCache();

app.MapGet("/api/v1/products", async (
    IProductService service,
    [FromQuery] string? search,
    CancellationToken ct) =>
{
    var products = await service.SearchAsync(search, ct);
    return Results.Ok(products);
})
.CacheOutput("ProductCatalog");

app.MapGet("/api/v1/warehouses/{code}/stock", async (
    string code,
    WarehouseDbContext db,
    CancellationToken ct) =>
{
    var items = await db.StockItems
        .Where(s => s.WarehouseCode == code)
        .Select(s => new StockItemDto(
            s.Id, s.ProductSku, s.WarehouseCode, s.OnHandQuantity, s.ReservedQuantity))
        .ToListAsync(ct);

    return Results.Ok(items);
})
.RequireAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
});
app.MapControllers();

app.Run();
