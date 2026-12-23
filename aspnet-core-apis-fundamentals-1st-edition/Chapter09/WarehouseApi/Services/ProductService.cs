using WarehouseApi.Contracts;
using WarehouseApi.Mappings;
using WarehouseApi.Models;
using WarehouseApi.Persistence;

namespace WarehouseApi.Services;

public class ProductService : IProductService
{
    private readonly InMemoryWarehouseStore _store;

    public ProductService(InMemoryWarehouseStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public Task<ProductDto?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default)
    {
        var product = _store.Products.FirstOrDefault(p => p.Sku == sku && p.IsActive);
        return Task.FromResult(product?.ToDto());
    }

    public Task<PagedResult<ProductDto>> SearchAsync(ProductSearchRequest request, CancellationToken cancellationToken = default)
    {
        var query = _store.Products.Where(p => p.IsActive).AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            query = query.Where(p => p.Name.Contains(request.SearchTerm) || p.Sku.Contains(request.SearchTerm));
        }

        var totalCount = query.Count();
        var items = query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(p => p.ToDto())
            .ToList();

        return Task.FromResult(new PagedResult<ProductDto>(items, totalCount, request.Page, request.PageSize));
    }

    public Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (_store.Products.Any(p => p.Sku == request.Sku))
        {
            throw new InvalidOperationException($"Product with SKU {request.Sku} already exists.");
        }

        var product = new Product
        {
            Sku = request.Sku,
            Name = request.Name,
            Description = request.Description,
            UnitPrice = request.UnitPrice,
            IsActive = true
        };

        _store.Products.Add(product);
        return Task.FromResult(product.ToDto());
    }

    public Task<ProductDto> UpdateAsync(string sku, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = _store.Products.FirstOrDefault(p => p.Sku == sku);
        if (product == null)
        {
            throw new KeyNotFoundException($"Product {sku} not found.");
        }

        product.Name = request.Name;
        product.Description = request.Description;
        product.UnitPrice = request.UnitPrice;

        return Task.FromResult(product.ToDto());
    }

    public Task DeactivateAsync(string sku, CancellationToken cancellationToken = default)
    {
        var product = _store.Products.FirstOrDefault(p => p.Sku == sku);
        if (product == null)
        {
            throw new KeyNotFoundException($"Product {sku} not found.");
        }

        product.IsActive = false;
        return Task.CompletedTask;
    }
}
