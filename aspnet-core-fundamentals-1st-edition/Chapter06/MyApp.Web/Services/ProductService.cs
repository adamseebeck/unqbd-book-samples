using System.Collections.Concurrent;
using MyApp.Web.Models;
using MyApp.Web.Pages.Products;

namespace MyApp.Web.Services;

public class ConcurrencyException(string message) : Exception(message);

public interface IProductService
{
    IAsyncEnumerable<Product> GetAllAsync();
    Task<Product?> GetByIdAsync(int id);
    // Throws ConcurrencyException when the product was deleted or changed during the update
    Task UpdateAsync(int id, ProductInput input);
    Task DeleteAsync(int id);
}

// In-memory store, so the pages run without a database
public class ProductService : IProductService
{
    private readonly ConcurrentDictionary<int, Product> _products = new()
    {
        [1] = new Product { Id = 1, Name = "Laptop", Price = 1299.00m },
        [2] = new Product { Id = 2, Name = "Phone", Price = 799.00m }
    };

    public async IAsyncEnumerable<Product> GetAllAsync()
    {
        foreach (var product in _products.Values.OrderBy(p => p.Id))
        {
            await Task.Delay(100); // stands in for a slow data source
            yield return product;
        }
    }

    public Task<Product?> GetByIdAsync(int id) =>
        Task.FromResult(_products.GetValueOrDefault(id));

    public Task UpdateAsync(int id, ProductInput input)
    {
        if (!_products.TryGetValue(id, out var current)
            || !_products.TryUpdate(id,
                new Product { Id = id, Name = input.Name, Price = input.Price }, current))
        {
            throw new ConcurrencyException($"Product {id} changed or was deleted.");
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id)
    {
        _products.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
