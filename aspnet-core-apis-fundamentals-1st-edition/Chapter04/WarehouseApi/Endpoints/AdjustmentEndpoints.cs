using WarehouseApi.Contracts;
using WarehouseApi.Services;

namespace WarehouseApi.Endpoints;

public static class AdjustmentEndpoints
{
    public static IEndpointRouteBuilder MapAdjustmentEndpoints(this IEndpointRouteBuilder app)
    {
        // Create stock adjustment
        app.MapPost("/inventory/adjustments", async (
            StockAdjustmentRequest request,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Sku) || request.Quantity == 0)
            {
                return Results.BadRequest(new { Error = "Invalid adjustment request" });
            }

            var success = await inventoryService.AdjustStockAsync(request, cancellationToken);
            if (!success)
            {
                var stock = await inventoryService.GetStockLevelAsync(request.WarehouseCode, request.Sku, cancellationToken);
                return stock is null ? Results.NotFound() : Results.Conflict(new { Error = "Not enough stock" });
            }

            return Results.Accepted($"/inventory/adjustments/{Guid.NewGuid()}");
        });

        return app;
    }
}
