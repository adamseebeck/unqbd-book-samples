using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Contracts;
using WarehouseApi.Services;

namespace WarehouseApi.Endpoints;

public static class StockEndpoints
{
    public static IEndpointRouteBuilder MapStockEndpoints(this IEndpointRouteBuilder app)
    {
        // Stock group
        var stockGroup = app.MapGroup("/api/warehouses/{warehouseCode}/stock")
            .WithTags("Stock");

        // GET /api/warehouses/{warehouseCode}/stock
        stockGroup.MapGet("/", async (
            string warehouseCode,
            [AsParameters] PaginationParameters pagination,
            [AsParameters] StockFilterParameters filters,
            IInventoryService service,
            CancellationToken ct) =>
        {
            if (!pagination.IsValid)
            {
                return Results.BadRequest(new { Error = "PageNumber must be 1 to 100000, PageSize 1 to 100" });
            }

            var filterWithWarehouse = filters with { WarehouseCode = warehouseCode };
            var result = await service.GetStockAsync(pagination, filterWithWarehouse, ct);
            return Results.Ok(result);
        });

        // GET /api/warehouses/{warehouseCode}/stock/{productSku}
        stockGroup.MapGet("/{productSku}", async (
            string warehouseCode,
            string productSku,
            IInventoryService service,
            CancellationToken ct) =>
        {
            var item = await service.GetStockItemAsync(warehouseCode, productSku, ct);
            return item is null
                ? Results.NotFound(new { Error = "Stock item not found" })
                : Results.Ok(item);
        });

        // POST /api/warehouses/{warehouseCode}/stock/{productSku}/adjustments
        stockGroup.MapPost("/{productSku}/adjustments", async (
            string warehouseCode,
            string productSku,
            StockAdjustmentRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IInventoryService service,
            CancellationToken ct) =>
        {
            if (string.IsNullOrEmpty(idempotencyKey))
            {
                return Results.BadRequest(new { Error = "Idempotency-Key header is required" });
            }

            // Validate reason code semantics
            var validReasons = new[] { "CORRECTION", "RECEIPT", "DAMAGE", "RETURN" };
            if (!validReasons.Contains(request.ReasonCode))
            {
                return Results.UnprocessableEntity(new {
                    Error = $"Invalid reason code. Must be one of: {string.Join(", ", validReasons)}"
                });
            }

            var result = await service.AdjustStockAsync(
                warehouseCode,
                productSku,
                request.QuantityChange,
                request.ReasonCode,
                idempotencyKey,
                ct);

            if (!result.Success)
            {
                if (result.StatusCode == 404)
                    return Results.NotFound(new { Error = result.ErrorMessage });
                if (result.StatusCode == 409)
                    return Results.Conflict(new { Error = result.ErrorMessage });

                return Results.BadRequest(new { Error = result.ErrorMessage });
            }

            if (result.WasDuplicate)
            {
                return Results.Ok(result.StockItem);
            }

            return Results.Created(
                $"/api/warehouses/{warehouseCode}/stock/{productSku}",
                result.StockItem);
        });

        // PUT /api/warehouses/{warehouseCode}/stock/{productSku} (Idempotent update)
        stockGroup.MapPut("/{productSku}", async (
            string warehouseCode,
            string productSku,
            UpdateStockRequest request,
            IInventoryService service,
            CancellationToken ct) =>
        {
            if (request.Reserved < 0 || request.OnHand < request.Reserved || request.ReorderThreshold < 0)
                return Results.BadRequest(new { Error = "Quantities must not be negative, and OnHand must cover Reserved" });

            var updated = await service.UpdateStockAsync(
                warehouseCode, productSku,
                request.OnHand, request.Reserved, request.ReorderThreshold, ct);

            if (!updated)
            {
                return Results.NotFound(new { Error = "Stock item not found" });
            }

            return Results.NoContent();
        });

        // DELETE /api/warehouses/{warehouseCode}/stock/{productSku}
        stockGroup.MapDelete("/{productSku}", async (
            string warehouseCode,
            string productSku,
            IInventoryService service,
            CancellationToken ct) =>
        {
            var deleted = await service.DeleteStockAsync(warehouseCode, productSku, ct);

            if (!deleted)
            {
                return Results.NotFound(new { Error = "Stock item not found" });
            }

            return Results.NoContent();
        });

        // Product search endpoint
        app.MapGet("/api/products", async (
            [AsParameters] ProductSearchRequest request,
            IInventoryService service,
            CancellationToken ct) =>
        {
            var pagination = new PaginationParameters(request.PageNumber, request.PageSize);

            if (!pagination.IsValid)
            {
                return Results.BadRequest(new { Error = "Invalid pagination parameters" });
            }

            var result = await service.SearchProductsAsync(request.SearchTerm, pagination, ct);
            return Results.Ok(result);
        })
        .WithTags("Products");

        return app;
    }
}
