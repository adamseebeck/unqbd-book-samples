using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Text.Json.Serialization;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance =
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";

        context.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    };
});

builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition =
        JsonIgnoreCondition.WhenWritingNull;
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

builder.Services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.DefaultIgnoreCondition =
        JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default);
});

builder.Services.AddControllers(options =>
{
    options.RespectBrowserAcceptHeader = true;
    options.ReturnHttpNotAcceptable = true;
})
.AddXmlSerializerFormatters();

builder.Services.AddControllers(options =>
{
    options.OutputFormatters.Add(new CsvOutputFormatter());
});

builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();

var app = builder.Build();

app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var problemDetailsService = context.RequestServices
            .GetRequiredService<IProblemDetailsService>();

        context.Response.StatusCode = exception switch
        {
            BadHttpRequestException badRequest => badRequest.StatusCode,
            ValidationException => StatusCodes.Status400BadRequest,
            NotFoundException => StatusCodes.Status404NotFound,
            ConcurrencyException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        var written = await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Title = "An error occurred",
                Detail = context.Response.StatusCode < 500 ? exception?.Message : null,
                Status = context.Response.StatusCode
            }
        });

        // The client accepts only another format, such as CSV
        if (!written)
            await context.Response.WriteAsync("An error occurred");
    });
});

// Minimal API example with proper status codes
app.MapGet("/api/orders/{id:guid}", async (
    Guid id,
    IOrderService orderService,
    CancellationToken cancellationToken) =>
{
    var order = await orderService.GetByIdAsync(id, cancellationToken);

    if (order is null)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Order not found",
            detail: $"No order exists with ID {id}");
    }

    return Results.Ok(order);
})
.WithName("GetOrderById");

app.MapPost("/api/orders", async (
    CreateOrderRequest request,
    IOrderService orderService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.CustomerName) || request.Items is not { Count: > 0 })
    {
        return Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Customer name and at least one item are required");
    }

    var createdOrder = await orderService.CreateAsync(request, cancellationToken);

    return Results.CreatedAtRoute(
        routeName: "GetOrderById",
        routeValues: new { id = createdOrder.Id },
        value: createdOrder);
});

app.MapPatch("/api/orders/{id:guid}", async (
    Guid id,
    UpdateOrderRequest request,
    IOrderService orderService,
    CancellationToken cancellationToken) =>
{
    var existingOrder = await orderService.GetByIdAsync(id, cancellationToken);

    if (existingOrder is null)
    {
        return Results.Problem(statusCode: 404, title: "Order not found");
    }

    if (request.CustomerName is not null
        && string.IsNullOrWhiteSpace(request.CustomerName))
    {
        return Results.Problem(statusCode: 400,
            title: "Customer name cannot be empty");
    }

    // Apply partial updates - only modify provided fields
    var updatedOrder = existingOrder with
    {
        CustomerName = request.CustomerName ?? existingOrder.CustomerName,
        OrderDate = request.OrderDate ?? existingOrder.OrderDate
    };

    await orderService.UpdateAsync(updatedOrder, cancellationToken);
    return Results.Ok(updatedOrder);
});

app.MapGet("/api/orders/export", async (
    IOrderService orderService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var orders = await orderService.GetAllAsync(cancellationToken);
    var acceptHeader = httpContext.Request.Headers.Accept.ToString();

    if (acceptHeader.Contains("text/csv"))
    {
        var csv = CsvOutputFormatter.ConvertToCsv(orders);
        return Results.Content(csv, "text/csv");
    }

    return Results.Ok(orders);
});

app.MapGet("/api/orders", async (
    [AsParameters] PaginationRequest request,
    IOrderService orderService,
    LinkGenerator linkGenerator,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    // Enforce page limits at the API boundary
    var pageNumber = Math.Max(request.PageNumber, 1);
    var pageSize = Math.Clamp(request.PageSize, 1, 100);

    var result = await orderService.GetPagedAsync(
        pageNumber,
        pageSize,
        request.SortBy,
        request.SortDirection,
        cancellationToken);

    httpContext.Response.AppendPaginationHeaders(
        result, linkGenerator, httpContext, "GetOrders",
        new { request.PageSize, request.SortBy, request.SortDirection });

    return Results.Ok(result);
})
.WithName("GetOrders");

app.MapControllers();

app.Run();

[JsonSerializable(typeof(OrderDto))]
[JsonSerializable(typeof(IEnumerable<OrderDto>))]
[JsonSerializable(typeof(CreateOrderRequest))]
[JsonSerializable(typeof(ProblemDetails))]
public partial class ApiJsonContext : JsonSerializerContext
{
}
