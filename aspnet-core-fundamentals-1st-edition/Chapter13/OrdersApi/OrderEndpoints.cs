public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders")
            .WithTags("Orders");

        group.MapGet("/", async (
            [AsParameters] PaginationRequest request,
            IOrderService service,
            LinkGenerator links,
            HttpContext ctx,
            CancellationToken ct) =>
        {
            var pageNumber = Math.Max(request.PageNumber, 1);
            var pageSize = Math.Clamp(request.PageSize, 1, 100);
            var result = await service.GetPagedAsync(
                pageNumber, pageSize, request.SortBy, request.SortDirection, ct);
            ctx.Response.AppendPaginationHeaders(result, links, ctx, "GetOrders",
                new { request.PageSize, request.SortBy, request.SortDirection });
            return Results.Ok(result);
        })
        .WithName("GetOrders");

        group.MapGet("/{id:guid}", async (
            Guid id,
            IOrderService service,
            CancellationToken ct) =>
        {
            var order = await service.GetByIdAsync(id, ct);
            return order is null
                ? Results.Problem(statusCode: 404, title: "Order not found")
                : Results.Ok(order);
        })
        .WithName("GetOrderById");

        group.MapPost("/", async (
            CreateOrderRequest request,
            IOrderService service,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.CustomerName) || request.Items is not { Count: > 0 })
                return Results.Problem(statusCode: 400, title: "Customer name and at least one item are required");

            var created = await service.CreateAsync(request, ct);
            return Results.CreatedAtRoute("GetOrderById", new { id = created.Id }, created);
        });

        group.MapPatch("/{id:guid}", async (
            Guid id,
            UpdateOrderRequest request,
            IOrderService service,
            CancellationToken ct) =>
        {
            var existing = await service.GetByIdAsync(id, ct);
            if (existing is null)
                return Results.Problem(statusCode: 404, title: "Order not found");

            if (request.CustomerName is not null
                && string.IsNullOrWhiteSpace(request.CustomerName))
                return Results.Problem(statusCode: 400,
                    title: "Customer name cannot be empty");

            var updated = existing with
            {
                CustomerName = request.CustomerName ?? existing.CustomerName,
                OrderDate = request.OrderDate ?? existing.OrderDate
            };
            await service.UpdateAsync(updated, ct);
            return Results.Ok(updated);
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            IOrderService service,
            CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        return app;
    }
}
