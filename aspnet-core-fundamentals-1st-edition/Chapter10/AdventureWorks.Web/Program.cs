using System.Security.Claims;
using AdventureWorks.Core;
using AdventureWorks.Core.Entities;
using AdventureWorks.Infrastructure.Data;
using AdventureWorks.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
        });
});

builder.Services.AddControllers();
builder.Services.AddValidation(); // Checks the input of Minimal API endpoints
builder.Services.AddScoped<OrderService>();

// Sign-in (Chapter 8)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // This API has no sign-in page, so it answers 401 or 403 instead of redirecting
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    // Sample data and a sign-in without a password, so you can try the endpoints.
    // Use the Chapter 8 login in a real application.
    app.MapPost("/dev/seed", async (ApplicationDbContext context) =>
    {
        var keyboard = new InventoryItem { Product = new Product { Name = "Keyboard", Price = 49.50m }, Quantity = 10 };
        var mouse = new InventoryItem { Product = new Product { Name = "Mouse", Price = 19.95m }, Quantity = 5 };
        // A second, empty storage place for the keyboard, so there is somewhere to move stock to
        var keyboardStore = new InventoryItem { Product = keyboard.Product, Quantity = 0 };
        context.AddRange(keyboard, mouse, keyboardStore);
        context.Add(new Customer { UserId = "alice", Name = "Alice" });
        context.Add(new Customer { UserId = "bob", Name = "Bob" });
        await context.SaveChangesAsync();
        return Results.Ok(new[] { keyboard, mouse, keyboardStore }.Select(i => new { i.Id, i.ProductId, i.Product.Name, i.Quantity }));
    });

    // The user "warehouse" gets the role that may move stock
    app.MapPost("/dev/login/{userId}", (string userId) => Results.SignIn(
        new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Role, userId == "warehouse" ? "Warehouse" : "Customer")
            ],
            CookieAuthenticationDefaults.AuthenticationScheme))));
}

app.MapPost("/orders", async (
    CreateOrderRequest request,
    ClaimsPrincipal user,
    OrderService orders,
    CancellationToken cancellationToken) =>
{
    var result = await orders.CreateOrderAsync(user, request, cancellationToken);
    return result.IsSuccess
        ? Results.Created($"/orders/{result.Value!.Id}", new { result.Value.Id, result.Value.RowVersion })
        : Results.BadRequest(new { error = result.Error });
})
.RequireAuthorization();

app.MapGet("/orders", async (ClaimsPrincipal user, OrderService orders, CancellationToken cancellationToken) =>
    Results.Ok(await orders.GetMyOrdersAsync(user, cancellationToken)))
.RequireAuthorization();

app.MapGet("/orders/summary", async (
    ClaimsPrincipal user,
    ApplicationDbContext context,
    OrderService orders,
    CancellationToken cancellationToken) =>
{
    // The customer ID comes from the signed-in user, never from the request
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var customer = await context.Customers
        .AsNoTracking()
        .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

    return customer is null
        ? Results.NotFound()
        : Results.Ok(await orders.GetUserOrdersAsync(customer.Id, cancellationToken));
})
.RequireAuthorization();

app.MapGet("/orders/{id:guid}", async (
    Guid id,
    ClaimsPrincipal user,
    OrderService orders,
    CancellationToken cancellationToken) =>
    await orders.GetOrderDetailsAsync(user, id, cancellationToken) is { } order
        ? Results.Ok(order)
        : Results.NotFound())
.RequireAuthorization();

app.MapPut("/orders/{id}", async (
    Guid id,
    UpdateOrderRequest request,
    ClaimsPrincipal user,
    ApplicationDbContext context) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    var order = await context.Orders
        .FirstOrDefaultAsync(o => o.Id == id && o.Customer.UserId == userId);

    if (order == null)
    {
        return Results.NotFound();
    }

    // Compare with the version the user was looking at, not the one just loaded
    context.Entry(order).Property(o => o.RowVersion).OriginalValue = request.RowVersion;

    order.UpdateDetails(request.OrderNumber, request.Notes);

    try
    {
        await context.SaveChangesAsync();
        return Results.Ok(order);
    }
    catch (DbUpdateConcurrencyException ex)
    {
        var entry = ex.Entries.Single();
        var databaseValues = await entry.GetDatabaseValuesAsync();

        if (databaseValues == null)
        {
            return Results.Conflict(new { error = "Order was deleted by another user" });
        }

        return Results.Conflict(new
        {
            error = "Order was modified by another user",
            currentValues = databaseValues.ToObject()
        });
    }
})
.RequireAuthorization();

app.MapPost("/inventory/transfer", async (
    Guid sourceId, Guid destinationId, int quantity, OrderService orders) =>
{
    var result = await orders.TransferInventoryAsync(sourceId, destinationId, quantity);
    return result.IsSuccess ? Results.NoContent() : Results.BadRequest(new { error = result.Error });
})
.RequireAuthorization(policy => policy.RequireRole("Warehouse"));

app.Run();
