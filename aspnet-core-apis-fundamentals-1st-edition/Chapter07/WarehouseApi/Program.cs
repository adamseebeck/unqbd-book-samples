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

builder.Services.AddControllers();
builder.Services.AddSingleton<IOrderService, OrderService>();

var app = builder.Build();

app.UseHttpsRedirection();

// Map endpoints
app.MapHealthEndpoints();
app.MapProductEndpoints();
app.MapWarehouseEndpoints();
app.MapStockEndpoints();

app.MapControllers();

app.Run();
