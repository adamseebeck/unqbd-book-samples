using Microsoft.Extensions.Options;
using WarehouseApi.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<DatabaseOptions>(
    builder.Configuration.GetSection("Database"));

builder.Services.Configure<WarehouseFeatureOptions>(
    builder.Configuration.GetSection("WarehouseFeatures"));

// Singleton: Shared state across all requests
builder.Services.AddSingleton<IWarehouseRepository, InMemoryWarehouseRepository>();

// Scoped: Per-request business logic
builder.Services.AddScoped<IInventoryService, InventoryService>();

// ANTI-PATTERN: Singleton depending on Scoped
// This registration will trigger scope validation exceptions
// builder.Services.AddSingleton<CaptiveDependencyDemoService>();

// CORRECT: Singleton depending on Singleton
builder.Services.AddSingleton<FixedWarehouseService>();

// Factory registration for complex initialization
// The container tracks the returned instance for disposal
builder.Services.AddSingleton<IStockAlertService>(serviceProvider =>
{
    var client = new HttpClient { BaseAddress = new Uri("https://alerts.warehouse.com") };
    return new StockAlertService(client);
});

// Enable scope validation in Development to catch captive dependencies
if (builder.Environment.IsDevelopment())
{
    builder.Host.UseDefaultServiceProvider(options =>
    {
        options.ValidateScopes = true;
        options.ValidateOnBuild = true;
    });
}

var app = builder.Build();

app.MapGet("/api/health/config", (
    IOptions<DatabaseOptions> dbOptions,
    IOptions<WarehouseFeatureOptions> featureOptions) =>
{
    var db = dbOptions.Value;
    var features = featureOptions.Value;

    return Results.Ok(new
    {
        DatabaseConfigured = !string.IsNullOrEmpty(db.ConnectionString),
        CommandTimeout = db.CommandTimeoutSeconds,
        RealTimeInventoryEnabled = features.EnableRealTimeInventory,
        DefaultPageSize = features.DefaultPageSize,
        AllowedOriginCount = features.AllowedOrigins.Length
    });
});

app.MapGet("/api/inventory/{sku}", async (
    string sku,
    string warehouseCode,
    IInventoryService inventoryService) =>
{
    var quantity = await inventoryService.GetStockQuantityAsync(sku, warehouseCode);
    return Results.Ok(new { Sku = sku, WarehouseCode = warehouseCode, Quantity = quantity });
});

app.Run();
