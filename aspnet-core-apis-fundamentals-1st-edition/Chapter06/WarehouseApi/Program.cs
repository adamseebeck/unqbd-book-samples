using WarehouseApi.Endpoints;
using WarehouseApi.RoutingConstraints;
using WarehouseApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Register services
builder.Services.AddSingleton<IHealthService, HealthService>();
builder.Services.AddSingleton<IProductService, ProductService>();
builder.Services.AddSingleton<IWarehouseService, WarehouseService>();
builder.Services.AddSingleton<IdempotencyContext>();
builder.Services.AddSingleton<IInventoryService, InventoryService>();

builder.Services.AddRouting(options =>
{
    options.ConstraintMap.Add("sku", typeof(SkuRouteConstraint));
});

var app = builder.Build();

// Map endpoints
app.MapHealthEndpoints();
app.MapProductEndpoints();
app.MapWarehouseEndpoints();
app.MapStockEndpoints();

app.Run();
