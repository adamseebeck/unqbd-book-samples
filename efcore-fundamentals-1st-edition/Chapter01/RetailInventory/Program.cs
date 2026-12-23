using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RetailInventory.Data;
using RetailInventory.Domain.Entities;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<RetailDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
        }));

using var host = builder.Build();
using var scope = host.Services.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<RetailDbContext>();

// Create a small sample database on the first run.
// Chapter 4 shows how to manage a real schema with migrations.
await context.Database.EnsureCreatedAsync();
if (!await context.Products.AnyAsync())
{
    var garden = new Category { Name = "Garden" };
    context.Products.AddRange(
        new Product { Name = "Hand Trowel", Sku = "GRD-001", StockQuantity = 4, Category = garden },
        new Product { Name = "Watering Can", Sku = "GRD-002", StockQuantity = 60, Category = garden });
    await context.SaveChangesAsync();
}

// Run both versions of the low-stock query
var categoryId = await context.Categories
    .Where(c => c.Name == "Garden")
    .Select(c => c.CategoryId)
    .SingleAsync();
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var queries = new ProductQueries(connectionString, context);

foreach (var product in queries.GetLowStockProducts(categoryId, threshold: 10))
{
    Console.WriteLine($"ADO.NET: {product.Name} ({product.Category.Name}), {product.StockQuantity} left");
}

foreach (var product in await queries.GetLowStockProductsAsync(categoryId, threshold: 10))
{
    Console.WriteLine($"EF Core: {product.Name} ({product.Category.Name}), {product.StockQuantity} left");
}
