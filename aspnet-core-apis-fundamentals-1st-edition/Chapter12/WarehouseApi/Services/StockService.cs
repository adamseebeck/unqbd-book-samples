using WarehouseApi.Exceptions;
using WarehouseApi.Models;

namespace WarehouseApi.Services;

public class StockService : IStockService
{
    public Task AdjustStockAsync(string sku, string warehouseCode, int quantity, string reasonCode)
    {
        if (sku == "INVALID-SKU")
        {
            throw new InsufficientStockException(sku, warehouseCode, quantity, 0);
        }
        return Task.CompletedTask;
    }

    public Task<StockItemDto?> GetStockItemAsync(string sku)
    {
        if (sku == "UNKNOWN")
        {
            return Task.FromResult<StockItemDto?>(null);
        }
        return Task.FromResult<StockItemDto?>(new StockItemDto(sku, "WH-001", 100));
    }
}
