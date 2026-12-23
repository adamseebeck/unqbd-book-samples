using Asp.Versioning;
using Asp.Versioning.Builder;
using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Services;

namespace WarehouseApi.Endpoints;

public static class WarehouseEndpoints
{
    public static IEndpointRouteBuilder MapWarehouseEndpoints(this IEndpointRouteBuilder app)
    {
        var versionSet = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(2, 0))
            .HasDeprecatedApiVersion(new ApiVersion(1, 0))
            .ReportApiVersions()
            .Build();

        app.MapGet("api/v{version:apiVersion}/warehouses/{code}/health",
            async (string code, IWarehouseService service) =>
        {
            var healthy = await service.IsHealthyAsync(code);
            return healthy ? Results.Ok() : Results.StatusCode(503);
        })
        .WithApiVersionSet(versionSet)
        .MapToApiVersion(1, 0)
        .MapToApiVersion(2, 0)
        .WithName("GetWarehouseHealth");

        app.MapGet("api/v{version:apiVersion}/warehouses/{code}/inventory",
            async (string code, [FromQuery] string? sku, IInventoryService service) =>
        {
            var items = await service.GetInventoryAsync(code, sku);
            return Results.Ok(items);
        })
        .WithApiVersionSet(versionSet)
        .MapToApiVersion(1, 0)
        .WithName("GetWarehouseInventoryV1");

        app.MapGet("api/v{version:apiVersion}/warehouses/{code}/inventory",
            async (string code, [FromQuery] string? sku, IInventoryService service) =>
        {
            var items = await service.GetInventoryAsync(code, sku);
            var enriched = items.Select(i => new
            {
                i.Sku,
                i.Quantity,
                i.ReservedQuantity,
                Available = i.Quantity - i.ReservedQuantity,
                i.LastUpdated
            });
            return Results.Ok(enriched);
        })
        .WithApiVersionSet(versionSet)
        .MapToApiVersion(2, 0)
        .WithName("GetWarehouseInventoryV2");

        return app;
    }
}
