using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Core.DTOs;
using ProductCatalog.Core.Interfaces;
using ProductCatalog.Web.Filters;

namespace ProductCatalog.Web.Endpoints;

public static class ProductEndpointsV2
{
    public static IEndpointRouteBuilder MapProductEndpointsV2(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v2/products")
            .WithTags("Products V2");

        group.MapGet("/", async Task<Ok<IEnumerable<ProductDto>>> (
            [FromQuery] string? q,
            IProductService service,
            CancellationToken cancellationToken,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20) =>
        {
            var results = await service.SearchAsync(
            q, Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
            return TypedResults.Ok(results);
        });

        group.MapGet("/{id:int}", async Task<Results<Ok<ProductDto>, NotFound>> (
            int id,
            IProductService service) =>
        {
            var product = await service.GetByIdAsync(id);
            return product is null
                ? TypedResults.NotFound()
                : TypedResults.Ok(product);
        })
        .WithName("GetProductV2");

        group.MapPost("/", async Task<Results<Created<ProductDto>, ValidationProblem>> (
            CreateProductRequest request,
            IProductService service,
            LinkGenerator links,
            HttpContext context) =>
        {
            var created = await service.CreateAsync(request);
            var url = links.GetUriByName(context, "GetProductV2", new { id = created.Id });

            return TypedResults.Created(url!, created);
        })
        .AddEndpointFilter<ValidationFilter<CreateProductRequest>>();

        group.MapPut("/{id:int}", async Task<Results<NoContent, NotFound, ValidationProblem>> (
            int id,
            UpdateProductRequest request,
            IProductService service) =>
        {
            var existing = await service.GetByIdAsync(id);
            if (existing is null)
            {
                return TypedResults.NotFound();
            }

            await service.UpdateAsync(id, request);
            return TypedResults.NoContent();
        })
        .AddEndpointFilter<ValidationFilter<UpdateProductRequest>>();

        // DELETE endpoint follows similar pattern to GET by ID

        return app;
    }
}
