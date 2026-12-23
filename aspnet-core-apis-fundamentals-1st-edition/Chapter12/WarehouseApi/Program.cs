using WarehouseApi.ErrorHandling;
using WarehouseApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Register exception handling services
builder.Services.AddSingleton<IExceptionToProblemDetailsMapper, ExceptionToProblemDetailsMapper>();

// Register application services
builder.Services.AddScoped<IStockService, StockService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();

// Add other services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// Exception handling must be first to catch errors from all subsequent middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();

// Other middleware
app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

// Minimal API endpoints
app.MapGet("/api/health", () => Results.Ok("Healthy"));
app.MapPost("/api/orders/{orderId}/allocate",
    async (string orderId, IOrderService orderService) =>
{
    await orderService.AllocateStockAsync(orderId);
    return Results.NoContent();
});

app.Run();
