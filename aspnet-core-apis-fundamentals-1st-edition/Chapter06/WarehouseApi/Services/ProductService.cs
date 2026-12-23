using System.Collections.Concurrent;
using WarehouseApi.Contracts;

namespace WarehouseApi.Services;

public class ProductService : IProductService
{
    private readonly ConcurrentDictionary<string, ProductResponse> _products = new();

    public Task<ProductResponse?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default)
    {
        _products.TryGetValue(sku, out var product);
        return Task.FromResult(product);
    }

    public Task<IEnumerable<ProductResponse>> SearchAsync(ProductSearchParameters parameters, CancellationToken cancellationToken = default)
    {
        // Chapter 6 adds validation of the page number and page size
        var query = _products.Values.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(parameters.SearchTerm))
        {
            query = query.Where(p => p.Name.Contains(parameters.SearchTerm, StringComparison.OrdinalIgnoreCase));
        }

        var result = query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        return Task.FromResult<IEnumerable<ProductResponse>>(result);
    }

    public Task<ProductResponse?> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = new ProductResponse(
            request.Sku,
            request.Name,
            request.Description,
            request.UnitPrice,
            true);

        if (!_products.TryAdd(request.Sku, product))
        {
            return Task.FromResult<ProductResponse?>(null); // Duplicate SKU
        }

        return Task.FromResult<ProductResponse?>(product);
    }

    public Task<ProductResponse?> UpdateAsync(string sku, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (!_products.ContainsKey(sku))
        {
            return Task.FromResult<ProductResponse?>(null);
        }

        var updated = new ProductResponse(
            sku,
            request.Name,
            request.Description,
            request.UnitPrice,
            request.IsActive);

        _products[sku] = updated;
        return Task.FromResult<ProductResponse?>(updated);
    }
}
