using System.Collections.Concurrent;
using WarehouseApi.Contracts;

namespace WarehouseApi.Services;

public class InventoryService : IInventoryService
{
    private readonly IdempotencyContext _idempotencyContext;
    private readonly ConcurrentDictionary<string, StockItem> _stockItems = new();
    private readonly List<Product> _products = new();
    private readonly object _stockLock = new();

    public InventoryService(IdempotencyContext idempotencyContext)
    {
        _idempotencyContext = idempotencyContext;

        // Seed sample data
        _stockItems.TryAdd("WH001-SKU1234",
            new StockItem("SKU1234", "WH001", 100, 10, 20));
        _stockItems.TryAdd("WH001-SKU5678",
            new StockItem("SKU5678", "WH001", 50, 5, 10));
        _stockItems.TryAdd("WH002-SKU1234",
            new StockItem("SKU1234", "WH002", 75, 0, 15));

        _products.Add(new Product("SKU1234", "Widget A", "Standard widget", 19.99m, true));
        _products.Add(new Product("SKU5678", "Widget B", "Premium widget", 29.99m, true));
    }

    public Task<PagedResult<StockItemResponse>> GetStockAsync(
        PaginationParameters pagination,
        StockFilterParameters filters,
        CancellationToken cancellationToken = default)
    {
        if (!pagination.IsValid)
        {
            throw new ArgumentException("Invalid pagination parameters");
        }

        var query = _stockItems.Values.AsEnumerable();

        if (!string.IsNullOrEmpty(filters.WarehouseCode))
            query = query.Where(s => s.WarehouseCode == filters.WarehouseCode);

        if (!string.IsNullOrEmpty(filters.ProductSku))
            query = query.Where(s => s.ProductSku == filters.ProductSku);

        if (filters.MinQuantity.HasValue)
            query = query.Where(s => s.OnHand >= filters.MinQuantity.Value);

        if (filters.MaxQuantity.HasValue)
            query = query.Where(s => s.OnHand <= filters.MaxQuantity.Value);

        query = filters.SortBy?.ToLowerInvariant() switch
        {
            "onhand" => filters.SortDescending
                ? query.OrderByDescending(s => s.OnHand)
                : query.OrderBy(s => s.OnHand),
            "available" => filters.SortDescending
                ? query.OrderByDescending(s => s.OnHand - s.Reserved)
                : query.OrderBy(s => s.OnHand - s.Reserved),
            _ => filters.SortDescending
                ? query.OrderByDescending(s => s.ProductSku)
                : query.OrderBy(s => s.ProductSku)
        };

        var totalCount = query.Count();
        var items = query
            .Skip(pagination.Skip)
            .Take(pagination.Take)
            .Select(s => new StockItemResponse(
                s.ProductSku,
                s.WarehouseCode,
                s.OnHand,
                s.Reserved,
                s.OnHand - s.Reserved,
                s.ReorderThreshold))
            .ToList();

        return Task.FromResult(new PagedResult<StockItemResponse>(
            items, totalCount, pagination.PageNumber, pagination.PageSize));
    }

    public Task<StockItemResponse?> GetStockItemAsync(
        string warehouseCode,
        string productSku,
        CancellationToken cancellationToken = default)
    {
        var key = $"{warehouseCode}-{productSku}";
        if (_stockItems.TryGetValue(key, out var item))
        {
            return Task.FromResult<StockItemResponse?>(new StockItemResponse(
                item.ProductSku,
                item.WarehouseCode,
                item.OnHand,
                item.Reserved,
                item.OnHand - item.Reserved,
                item.ReorderThreshold));
        }
        return Task.FromResult<StockItemResponse?>(null);
    }

    public Task<StockAdjustmentResult> AdjustStockAsync(
        string warehouseCode,
        string productSku,
        int quantityChange,
        string reasonCode,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        lock (_stockLock)
        {
            var requestHash = _idempotencyContext.CreateRequestHash(
                warehouseCode, productSku, quantityChange, reasonCode);

            if (_idempotencyContext.TryGetEntry(idempotencyKey, out var existingEntry)
                && existingEntry is not null)
            {
                if (!_idempotencyContext.ValidateRequestHash(existingEntry, warehouseCode, productSku, quantityChange, reasonCode))
                {
                    return Task.FromResult(new StockAdjustmentResult(
                        false, null, "Idempotency key reused with different request payload", false, 409));
                }

                return Task.FromResult(new StockAdjustmentResult(
                    true, (StockItemResponse?)existingEntry.Response, null, true, existingEntry.StatusCode));
            }

            var key = $"{warehouseCode}-{productSku}";
            if (!_stockItems.TryGetValue(key, out var item))
            {
                return Task.FromResult(new StockAdjustmentResult(
                    false, null, "Stock item not found", false, 404));
            }

            if (item.OnHand + quantityChange < item.Reserved)
            {
                return Task.FromResult(new StockAdjustmentResult(
                    false, null, "Insufficient stock available", false, 409));
            }

            var updated = item with { OnHand = item.OnHand + quantityChange };
            _stockItems[key] = updated;

            var response = new StockItemResponse(
                updated.ProductSku,
                updated.WarehouseCode,
                updated.OnHand,
                updated.Reserved,
                updated.OnHand - updated.Reserved,
                updated.ReorderThreshold);

            _idempotencyContext.Store(idempotencyKey, response, 201, requestHash);

            return Task.FromResult(new StockAdjustmentResult(
                true, response, null, false, 201));
        }
    }

    public Task<bool> UpdateStockAsync(
        string warehouseCode,
        string productSku,
        int onHand,
        int reserved,
        int reorderThreshold,
        CancellationToken cancellationToken = default)
    {
        lock (_stockLock)
        {
            var key = $"{warehouseCode}-{productSku}";

            if (!_stockItems.ContainsKey(key))
            {
                return Task.FromResult(false);
            }

            var updated = new StockItem(productSku, warehouseCode, onHand, reserved, reorderThreshold);
            _stockItems[key] = updated;
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteStockAsync(
        string warehouseCode,
        string productSku,
        CancellationToken cancellationToken = default)
    {
        lock (_stockLock)
        {
            var key = $"{warehouseCode}-{productSku}";
            return Task.FromResult(_stockItems.TryRemove(key, out _));
        }
    }

    public Task<PagedResult<ProductResponse>> SearchProductsAsync(
        string? searchTerm,
        PaginationParameters pagination,
        CancellationToken cancellationToken = default)
    {
        if (!pagination.IsValid)
        {
            throw new ArgumentException("Invalid pagination parameters");
        }

        var query = _products.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(p =>
                p.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                p.Sku.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
        }

        var totalCount = query.Count();
        var items = query
            .Skip(pagination.Skip)
            .Take(pagination.Take)
            .Select(p => new ProductResponse(
                p.Sku, p.Name, p.Description, p.UnitPrice, p.IsActive))
            .ToList();

        return Task.FromResult(new PagedResult<ProductResponse>(
            items, totalCount, pagination.PageNumber, pagination.PageSize));
    }

    private record StockItem(
        string ProductSku,
        string WarehouseCode,
        int OnHand,
        int Reserved,
        int ReorderThreshold);

    private record Product(
        string Sku,
        string Name,
        string? Description,
        decimal UnitPrice,
        bool IsActive);
}
