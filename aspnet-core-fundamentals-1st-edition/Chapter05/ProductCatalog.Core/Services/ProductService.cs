using System.Collections.Concurrent;
using ProductCatalog.Core.DTOs;
using ProductCatalog.Core.Interfaces;

namespace ProductCatalog.Core.Services;

// In-memory store, so the example runs without a database
public class ProductService : IProductService
{
    private static readonly ConcurrentDictionary<int, ProductDto> Products = new()
    {
        [1] = new ProductDto(1, "Laptop", 1299.00m, "LAP-1001"),
        [2] = new ProductDto(2, "Phone", 799.00m, "PHN-2001")
    };

    private static int _lastId = 2;

    public Task<ProductDto?> GetByIdAsync(int id) =>
        Task.FromResult(Products.GetValueOrDefault(id));

    public Task<IEnumerable<ProductDto>> SearchAsync(string? query, int page, int pageSize)
    {
        var results = Products.Values
            .Where(p => string.IsNullOrEmpty(query)
                || p.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Id)
            .Skip((int)Math.Min((page - 1L) * pageSize, int.MaxValue))
            .Take(pageSize)
            .ToList();

        return Task.FromResult<IEnumerable<ProductDto>>(results);
    }

    public Task<ProductDto> CreateAsync(CreateProductRequest request)
    {
        var product = new ProductDto(
            Interlocked.Increment(ref _lastId), request.Name, request.Price, request.Sku);
        Products[product.Id] = product;
        return Task.FromResult(product);
    }

    public Task UpdateAsync(int id, UpdateProductRequest request)
    {
        // If another request changed the product in between, read it again and retry
        while (Products.TryGetValue(id, out var product))
        {
            var updated = product with
            {
                Name = request.Name ?? product.Name,
                Price = request.Price ?? product.Price
            };

            if (Products.TryUpdate(id, updated, product))
            {
                break;
            }
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id)
    {
        Products.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
