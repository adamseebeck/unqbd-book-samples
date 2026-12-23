using System.Collections.Concurrent;
using WarehouseApi.Contracts;

namespace WarehouseApi.Services;

public class InventoryService : IInventoryService
{
    private static readonly ConcurrentDictionary<string, ProductSummary> _products = new()
    {
        ["SKU-001"] = new ProductSummary("SKU-001", "Industrial Shelf Bracket", 12.99m, true),
        ["SKU-002"] = new ProductSummary("SKU-002", "Heavy Duty Casters (Set of 4)", 45.50m, true)
    };

    private static readonly ConcurrentDictionary<(string Warehouse, string Sku), StockLevelResponse> _stock = new()
    {
        [("WH-01", "SKU-001")] = new StockLevelResponse("SKU-001", "WH-01", 150, 20, 130),
        [("WH-01", "SKU-002")] = new StockLevelResponse("SKU-002", "WH-01", 75, 10, 65)
    };

    private static readonly object _stockLock = new();

    public Task<ProductSummary?> GetProductAsync(string sku, CancellationToken cancellationToken = default)
    {
        _products.TryGetValue(sku, out var product);
        return Task.FromResult(product);
    }

    public Task<StockLevelResponse?> GetStockLevelAsync(
        string warehouseCode,
        string sku,
        CancellationToken cancellationToken = default)
    {
        _stock.TryGetValue((warehouseCode, sku), out var stock);
        return Task.FromResult(stock);
    }

    public Task<IReadOnlyList<ProductSummary>> SearchProductsAsync(
        string? searchTerm = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _products.Values.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(p => p.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
        }

        if (isActive.HasValue)
        {
            query = query.Where(p => p.IsActive == isActive.Value);
        }

        return Task.FromResult<IReadOnlyList<ProductSummary>>(query.ToList());
    }

    public Task<ProductSummary?> CreateProductAsync(ProductSummary product, CancellationToken cancellationToken = default)
    {
        // Null means that the SKU already exists
        return Task.FromResult(_products.TryAdd(product.Sku, product) ? product : null);
    }

    public Task<ProductSummary?> UpdateProductAsync(string sku, ProductSummary product, CancellationToken cancellationToken = default)
    {
        if (!_products.ContainsKey(sku))
            return Task.FromResult<ProductSummary?>(null);

        _products[sku] = product;
        return Task.FromResult<ProductSummary?>(product);
    }

    public Task<bool> DeactivateProductAsync(string sku, CancellationToken cancellationToken = default)
    {
        if (!_products.TryGetValue(sku, out var product))
            return Task.FromResult(false);

        _products[sku] = product with { IsActive = false };
        return Task.FromResult(true);
    }

    public Task<bool> AdjustStockAsync(StockAdjustmentRequest request, CancellationToken cancellationToken = default)
    {
        lock (_stockLock)
        {
            if (!_stock.TryGetValue((request.WarehouseCode, request.Sku), out var current))
                return Task.FromResult(false);

            var newOnHand = current.OnHand + request.Quantity;
            if (newOnHand < current.Reserved) return Task.FromResult(false);

            _stock[(request.WarehouseCode, request.Sku)] = current with
            {
                OnHand = newOnHand,
                Available = newOnHand - current.Reserved
            };
            return Task.FromResult(true);
        }
    }
}
