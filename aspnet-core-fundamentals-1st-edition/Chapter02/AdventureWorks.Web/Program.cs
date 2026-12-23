using AdventureWorks.Core.Configuration;
using AdventureWorks.Core.Interfaces;
using AdventureWorks.Infrastructure.Data;
using AdventureWorks.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Configuration precedence: Command line > Environment Variables >
// User Secrets (Dev) > appsettings.{Environment}.json > appsettings.json
// Note: CreateBuilder sets this up automatically

// Options pattern with validation
builder.Services.AddOptions<FeatureFlags>()
    .Bind(builder.Configuration.GetSection("FeatureFlags"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Service lifetimes
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

// Standard EF Core registration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string not configured")));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.Map("/error", () => Results.Problem());

app.MapGet("/api/orders/{id}", async (
    int id,
    IOrderRepository repository,
    IOptions<FeatureFlags> features) =>
{
    if (!features.Value.EnableNewCheckout)
    {
        return Results.StatusCode(503);
    }

    var order = await repository.GetByIdAsync(id);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

app.Run();
