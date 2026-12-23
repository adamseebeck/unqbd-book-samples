using Microsoft.AspNetCore.Authorization;
using ECommerceApp.Core.DTOs;
using ECommerceApp.Core.Interfaces;

namespace ECommerceApp.Web.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapApiV1Endpoints(this IEndpointRouteBuilder app)
    {
        var apiV1 = app.MapGroup("/api/v1")
            .WithTags("API v1");

        var products = apiV1.MapGroup("/products")
            .WithTags("Products");

        products.MapGet("/", async (IProductService service) =>
        {
            var items = await service.GetAllAsync();
            return Results.Ok(items);
        });

        products.MapGet("/{id:int:min(1)}", async (int id, IProductService service,
            LinkGenerator linker, HttpContext context) =>
        {
            var product = await service.GetByIdAsync(id);
            if (product is null) return Results.NotFound();

            var reviewsUrl = linker.GetPathByName(context, "GetProductReviews", new { productId = id });
            return Results.Ok(new
            {
                product.Id,
                product.Name,
                ReviewsLink = reviewsUrl
            });
        })
        .WithName("GetProductById")
        .Produces(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        products.MapGet("/category/{category:productCategory}",
            async (string category, IProductService service) =>
        {
            var items = await service.GetByCategoryAsync(category);
            return Results.Ok(items);
        })
        .WithName("GetProductsByCategory");

        var reviews = products.MapGroup("/{productId:int}/reviews")
            .WithTags("Reviews");

        reviews.MapGet("/", async (int productId, IReviewService service) =>
        {
            var reviews = await service.GetByProductIdAsync(productId);
            return Results.Ok(reviews);
        })
        .WithName("GetProductReviews");

        reviews.MapPost("/", [Authorize] async (int productId, ReviewDto dto,
            IReviewService service) =>
        {
            var review = await service.CreateAsync(productId, dto);
            return Results.CreatedAtRoute("GetProductReviews",
                new { productId }, review);
        });

        return app;
    }
}
