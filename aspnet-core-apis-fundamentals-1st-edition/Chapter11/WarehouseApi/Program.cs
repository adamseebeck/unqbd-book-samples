// Program.cs
using OpenTelemetry.Trace;
using WarehouseApi.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddValidation();
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();
builder.Services.AddReservationServices();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing
    .AddSource("Microsoft.AspNetCore", "Warehouse.Inventory")
    .AddConsoleExporter());

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
    await DbInitializer.SeedAsync(context);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.MapReservationEndpoints();
app.MapControllers();
app.MapStockEndpoints();
app.Run();
