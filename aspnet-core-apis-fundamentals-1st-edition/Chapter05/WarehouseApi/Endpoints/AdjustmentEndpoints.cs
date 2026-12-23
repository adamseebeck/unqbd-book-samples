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
                return Results.NotFound(new { Error = "Stock item not found or not enough stock" });
            }

            return Results.Accepted($"/inventory/adjustments/{Guid.NewGuid()}");
        });

        return app;
    }
}
