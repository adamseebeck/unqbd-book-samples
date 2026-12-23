using WarehouseApi.Configuration;
using WarehouseApi.Contracts;
using WarehouseApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddValidation();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddWarehouseServices();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapGet("/api/warehouses/{warehouseCode}/stock/{sku}", async (
    string warehouseCode,
    string sku,
    IInventoryService inventoryService,
    CancellationToken cancellationToken) =>
{
    var stock = await inventoryService.GetStockAsync(warehouseCode, sku, cancellationToken);
    return stock is not null ? Results.Ok(stock) : Results.NotFound();
});

app.MapGet("/api/warehouses/{warehouseCode}/stock", async (
    string warehouseCode,
    IInventoryService inventoryService,
    CancellationToken cancellationToken) =>
{
    var stock = await inventoryService.GetStockByWarehouseAsync(warehouseCode, cancellationToken);
    return Results.Ok(stock);
});

app.MapPost("/api/warehouses/{warehouseCode}/stock/{sku}/adjustments", async (
    string warehouseCode,
    string sku,
    StockAdjustmentRequest request,
    IInventoryService inventoryService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var adjustment = await inventoryService.AdjustStockAsync(
            warehouseCode, sku, request, cancellationToken);
        return Results.Created(
            $"/api/warehouses/{warehouseCode}/stock/{sku}",
            adjustment);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(
            title: "Adjustment failed",
            detail: ex.Message,
            statusCode: StatusCodes.Status409Conflict);
    }
});

app.MapControllers();

app.Run();
