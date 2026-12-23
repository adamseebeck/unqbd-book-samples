using WarehouseApi.Contracts;
using WarehouseApi.Mappings;

namespace WarehouseApi.Endpoints;

public static class StockEndpoints
{
    public static IEndpointRouteBuilder MapStockEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/warehouses/{warehouseCode}/stock/{sku}", async (
            string warehouseCode,
            string sku,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            var stock = await inventoryService.GetStockAsync(sku, warehouseCode, cancellationToken);
            return stock is not null ? Results.Ok(stock.ToDto()) : Results.NotFound();
        });

        app.MapPost("/api/warehouses/{warehouseCode}/stock/{sku}/adjustments", async (
            string warehouseCode,
            string sku,
            StockAdjustmentRequest request,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            var stock = await inventoryService.GetStockAsync(sku, warehouseCode, cancellationToken);
            if (stock is null)
            {
                return Results.NotFound();
            }

            try
            {
                await inventoryService.AdjustStockAsync(new StockAdjustment
                {
                    StockItemId = stock.Id,
                    ReasonCode = request.ReasonCode,
                    QuantityChange = request.QuantityChange
                }, cancellationToken);

                return Results.NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Results.Problem(
                    title: "Adjustment failed",
                    detail: ex.Message,
                    statusCode: StatusCodes.Status409Conflict);
            }
        });

        return app;
    }
}
