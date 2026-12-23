using WarehouseApi.Endpoints;
using WarehouseApi.RoutingConstraints;
using WarehouseApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IHealthService, HealthService>();
builder.Services.AddSingleton<IProductService, ProductService>();
builder.Services.AddSingleton<IWarehouseService, WarehouseService>();
builder.Services.AddSingleton<IdempotencyContext>();
builder.Services.AddSingleton<IInventoryService, InventoryService>();
builder.Services.AddSingleton<IOrderService, OrderService>();
builder.Services.AddRouting(options =>
{
    options.ConstraintMap.Add("sku", typeof(SkuRouteConstraint));
});

builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();
builder.Services.AddControllers();
builder.Services.AddValidation();
builder.Services.AddCors(options =>
{
    options.AddPolicy("IntegrationClients", policy =>
    {
        policy.WithOrigins(
                "https://warehouse-portal.company.com",
                "https://erp-integration.company.com")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseHttpsRedirection();
app.UseCors("IntegrationClients");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthEndpoints();
app.MapProductEndpoints();
app.MapWarehouseEndpoints();
app.MapStockEndpoints();

app.Run();
