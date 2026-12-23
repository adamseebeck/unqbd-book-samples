using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddWarehouseAuthentication(builder.Configuration);
builder.Services.AddWarehouseAuthorization();
builder.Services.AddWarehouseCors(builder.Configuration);

builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddDbContext<WarehouseDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.Configure<RouteHandlerOptions>(
    options => options.ThrowOnBadRequest = false);

var app = builder.Build();

app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
app.UseCors("IntegrationClients");
app.UseAuthentication();
app.UseAuthorization();

var stockApi = app.MapGroup("/api/stock")
    .RequireAuthorization(AuthorizationPolicies.RequireWarehouseAccess);

stockApi.MapGet("/{warehouseId}", async (int warehouseId, IInventoryService service) =>
{
    return Results.Ok(await service.GetStockAsync(warehouseId, CancellationToken.None));
});

var orderApi = app.MapGroup("/api/orders");
orderApi.MapGet("/{orderId}", async (int orderId, ClaimsPrincipal user, IOrderService service) =>
{
    var order = await service.GetOrderAsync(orderId);
    var clientId = user.FindFirstValue(ClaimTypes.NameIdentifier);

    // A client can read only its own orders; a supervisor can read all of them
    return order is not null && (user.IsInRole(UserRoles.Supervisor) || order.ClientId == clientId)
        ? Results.Ok(order)
        : Results.NotFound();
}).RequireAuthorization(AuthorizationPolicies.RequireIntegrationClientOrSupervisor);

orderApi.MapPost("/", async (CreateOrderRequest request, ClaimsPrincipal user, IOrderService service) =>
{
    var clientId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (clientId is null) return Results.Forbid();

    var order = await service.CreateOrderAsync(request, clientId);
    return Results.Created($"/api/orders/{order.Id}", order);
}).RequireAuthorization(AuthorizationPolicies.RequireIntegrationClientOrSupervisor);

app.MapControllers();

app.Run();
