using WarehouseApi.Endpoints;
using WarehouseApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Register services (using Singleton for in-memory stores in this chapter)
builder.Services.AddSingleton<IInventoryService, InventoryService>();
builder.Services.AddSingleton<IHealthService, HealthService>();

builder.Services.AddSingleton<IProductService, ProductService>();
builder.Services.AddSingleton<IWarehouseService, WarehouseService>();

builder.Services.AddRouting(options =>
{
    options.ConstraintMap.Add("sku", typeof(WarehouseApi.RoutingConstraints.SkuRouteConstraint));
});

var app = builder.Build();

// Configure endpoints
app.MapInventoryEndpoints();
app.MapHealthEndpoints();
app.MapAdjustmentEndpoints();

app.MapProductEndpoints();
app.MapWarehouseEndpoints();

app.Run();
