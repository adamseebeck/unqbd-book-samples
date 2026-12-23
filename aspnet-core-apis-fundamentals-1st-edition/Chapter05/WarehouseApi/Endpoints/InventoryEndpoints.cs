using WarehouseApi.Contracts;
using WarehouseApi.Services;

namespace WarehouseApi.Endpoints;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        // Get product by SKU using inline lambda
        app.MapGet("/products/{sku}", async (
            string sku,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            var product = await inventoryService.GetProductAsync(sku, cancellationToken);

            if (product is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(product);
        });

        // Get stock level for specific warehouse and SKU
        app.MapGet("/warehouses/{warehouseCode}/stock/{sku}", async (
            string warehouseCode,
            string sku,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            var stock = await inventoryService.GetStockLevelAsync(warehouseCode, sku, cancellationToken);

            if (stock is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(stock);
        });

        // Search products with query string filtering
        app.MapGet("/products", async (
            string? search,
            bool? isActive,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            var products = await inventoryService.SearchProductsAsync(search, isActive, cancellationToken);
            return Results.Ok(products);
        });

        // Create product
        app.MapPost("/products", async (
            ProductSummary product,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(product.Sku))
                return Results.BadRequest(new { Error = "SKU is required" });

            var created = await inventoryService.CreateProductAsync(product, cancellationToken);
            return created is null
                ? Results.Conflict(new { Error = "SKU already exists" })
                : Results.Created($"/products/{created.Sku}", created);
        });

        // Update product
        app.MapPut("/products/{sku}", async (
            string sku,
            ProductSummary product,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            if (sku != product.Sku)
            {
                return Results.BadRequest(new { Error = "SKU mismatch" });
            }

            var updated = await inventoryService.UpdateProductAsync(sku, product, cancellationToken);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        });

        // Deactivate product
        app.MapDelete("/products/{sku}", async (
            string sku,
            IInventoryService inventoryService,
            CancellationToken cancellationToken) =>
        {
            var success = await inventoryService.DeactivateProductAsync(sku, cancellationToken);
            return success ? Results.NoContent() : Results.NotFound();
        });

        return app;
    }
}
