using WarehouseApi.Contracts;
using WarehouseApi.Mappings;
using WarehouseApi.Models;
using WarehouseApi.Persistence;

namespace WarehouseApi.Services;

public class InventoryService : IInventoryService
{
    private readonly InMemoryWarehouseStore _store;

    public InventoryService(InMemoryWarehouseStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public Task<StockItemDto?> GetStockAsync(string warehouseCode, string sku, CancellationToken cancellationToken = default)
    {
        var item = _store.StockItems.FirstOrDefault(s =>
            s.WarehouseCode == warehouseCode && s.Sku == sku);
        return Task.FromResult(item?.ToDto());
    }

    public Task<IReadOnlyList<StockItemDto>> GetStockByWarehouseAsync(string warehouseCode, CancellationToken cancellationToken = default)
    {
        var items = _store.StockItems
            .Where(s => s.WarehouseCode == warehouseCode)
            .OrderBy(s => s.Sku)
            .Take(100)
            .Select(s => s.ToDto())
            .ToList();

        return Task.FromResult<IReadOnlyList<StockItemDto>>(items);
    }

    public Task<StockAdjustmentDto> AdjustStockAsync(string warehouseCode, string sku, StockAdjustmentRequest request, CancellationToken cancellationToken = default)
    {
        var item = _store.StockItems.FirstOrDefault(s =>
            s.WarehouseCode == warehouseCode && s.Sku == sku);

        if (item == null)
        {
            item = new StockItem
            {
                WarehouseCode = warehouseCode,
                Sku = sku,
                OnHand = 0,
                Reserved = 0,
                ReorderThreshold = request.ReorderThreshold ?? 10
            };
        }

        var previousOnHand = item.OnHand;
        var newOnHand = item.OnHand + request.QuantityChange;

        if (newOnHand < item.Reserved)
        {
            throw new InvalidOperationException(
                $"Cannot reduce stock below the reserved quantity. Current: {previousOnHand}, " +
                $"Reserved: {item.Reserved}, Change: {request.QuantityChange}");
        }

        if (!_store.StockItems.Contains(item))
        {
            _store.StockItems.Add(item);
        }

        item.OnHand = newOnHand;

        var adjustment = new StockAdjustment
        {
            Id = Guid.NewGuid(),
            WarehouseCode = warehouseCode,
            Sku = sku,
            QuantityChange = request.QuantityChange,
            PreviousOnHand = previousOnHand,
            NewOnHand = item.OnHand,
            ReasonCode = request.ReasonCode,
            Timestamp = DateTime.UtcNow
        };

        _store.Adjustments.Add(adjustment);

        return Task.FromResult(adjustment.ToDto());
    }

    public Task ReserveStockAsync(string warehouseCode, string sku, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Quantity must be positive.", nameof(quantity));
        }

        var item = _store.StockItems.FirstOrDefault(s =>
            s.WarehouseCode == warehouseCode && s.Sku == sku);

        if (item == null)
        {
            throw new KeyNotFoundException($"Stock item not found for {sku} in {warehouseCode}.");
        }

        var available = item.OnHand - item.Reserved;
        if (available < quantity)
        {
            throw new InvalidOperationException($"Insufficient stock. Available: {available}, Requested: {quantity}");
        }

        item.Reserved += quantity;
        return Task.CompletedTask;
    }
}
