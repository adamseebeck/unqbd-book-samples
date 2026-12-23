using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Contracts;
using WarehouseApi.RoutingConstraints;
using WarehouseApi.Services;

namespace WarehouseApi.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/products", async (
            [AsParameters] ProductSearchParameters parameters,
            IProductService service,
            CancellationToken cancellationToken) =>
        {
            var products = await service.SearchAsync(parameters, cancellationToken);
            return Results.Ok(products);
        });

        app.MapGet("/api/products/{sku:sku}", async (
            [FromRoute] string sku,
            IProductService service,
            CancellationToken cancellationToken) =>
        {
            var product = await service.GetBySkuAsync(sku, cancellationToken);
            return product is null ? Results.NotFound() : Results.Ok(product);
        });

        app.MapPost("/api/products", async (
            CreateProductRequest request,
            [FromHeader(Name = "X-Idempotency-Key")] string? idempotencyKey,
            IProductService service,
            CancellationToken cancellationToken) =>
        {
            if (!SkuRouteConstraint.SkuPattern.IsMatch(request.Sku ?? ""))
                return Results.BadRequest("A SKU has three capital letters and four digits");

            var created = await service.CreateAsync(request, cancellationToken);

            if (created is null)
            {
                return Results.Conflict($"SKU {request.Sku} already exists");
            }

            return Results.Created($"/api/products/{created.Sku}", created);
        });

        app.MapPut("/api/products/{sku:sku}", async (
            string sku,
            UpdateProductRequest request,
            IProductService service,
            CancellationToken cancellationToken) =>
        {
            var updated = await service.UpdateAsync(sku, request, cancellationToken);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        });

        return app;
    }
}
