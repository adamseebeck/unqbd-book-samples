using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

public interface IProductService
{
    Task<Product?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Product> CreateAsync(Product product, CancellationToken ct = default);
}

public class ProductService : IProductService
{
    private readonly IProductRepository _repository;
    private readonly IDistributedCache _cache;
    private readonly IInventoryService _inventory;
    private readonly JsonSerializerOptions _jsonOptions;

    public ProductService(
        IProductRepository repository,
        IDistributedCache cache,
        IInventoryService inventory)
    {
        _repository = repository;
        _cache = cache;
        _inventory = inventory;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var cacheKey = $"product:{id}";
        var cached = await _cache.GetStringAsync(cacheKey, ct);

        if (!string.IsNullOrEmpty(cached))
        {
            return JsonSerializer.Deserialize<Product>(cached, _jsonOptions);
        }

        var product = await _repository.GetByIdAsync(id, ct);

        if (product is null)
        {
            return null;
        }

        // Enrich with inventory data using resilient HTTP call
        var inventory = await _inventory.GetStockAsync(id, ct);
        product.StockQuantity = inventory?.Quantity ?? 0;

        // Do not cache a product whose stock level is unknown
        if (inventory is null)
        {
            return product;
        }

        await _cache.SetStringAsync(
            cacheKey,
            JsonSerializer.Serialize(product, _jsonOptions),
            new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(10),
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
            },
            ct);

        return product;
    }

    public async Task<Product> CreateAsync(Product product, CancellationToken ct = default)
    {
        // Business logic validation
        if (string.IsNullOrWhiteSpace(product.Name))
        {
            throw new ArgumentException("Product name is required");
        }

        if (product.Price < 0)
        {
            throw new ArgumentException("Price cannot be negative");
        }

        product.Id = 0; // The database assigns the ID

        // The first read adds the stock level and caches the product
        return await _repository.CreateAsync(product, ct);
    }
}
