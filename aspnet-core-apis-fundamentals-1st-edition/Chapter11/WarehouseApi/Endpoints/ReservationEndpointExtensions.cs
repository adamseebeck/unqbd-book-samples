public static class ReservationEndpointExtensions
{
    public static IServiceCollection AddReservationServices(
        this IServiceCollection services)
    {
        services.AddScoped<IStockQueryService, StockQueryService>();
        services.AddScoped<IReservationService, ReservationService>();

        return services;
    }

    public static IEndpointRouteBuilder MapReservationEndpoints(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/stock", async (
            [AsParameters] StockQueryFilter filter,
            IStockQueryService queryService,
            CancellationToken cancellationToken) =>
        {
            var result = await queryService.QueryAsync(filter, cancellationToken);
            return Results.Ok(result);
        });

        app.MapPost("/api/reservations", async (
            ReservationRequest request,
            IReservationService reservationService,
            CancellationToken cancellationToken) =>
        {
            var response = await reservationService.ReserveAsync(
                request,
                cancellationToken);

            if (!response.Success)
            {
                return response.ErrorCode switch
                {
                    "SKU_NOT_FOUND" => Results.NotFound(),
                    "ORDER_NOT_FOUND" => Results.NotFound(),
                    "ORDER_LINE_NOT_FOUND" => Results.NotFound(),
                    "INVALID_QUANTITY" => Results.BadRequest(response),
                    "ORDER_NOT_PENDING" => Results.Conflict(response),
                    "INSUFFICIENT_STOCK" => Results.Conflict(response),
                    "CONCURRENCY_CONFLICT" => Results.Conflict(response),
                    _ => throw new InvalidOperationException(
                        $"Unexpected reservation error: {response.ErrorCode}")
                };
            }

            return Results.Ok(response);
        });

        return app;
    }
}
