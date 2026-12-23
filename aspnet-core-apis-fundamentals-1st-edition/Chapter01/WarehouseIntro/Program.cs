var builder = WebApplication.CreateBuilder(args);

// Register services in the dependency injection container
builder.Services.AddSingleton<IWarehouseService, WarehouseService>();

var app = builder.Build();

// Configure the HTTP request pipeline
app.MapGet("/api/warehouses/{code}", async (string code, IWarehouseService service) =>
{
    var summary = await service.GetSummaryAsync(code);

    if (summary is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(summary);
});

app.Run();
