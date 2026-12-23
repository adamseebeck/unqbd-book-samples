using WarehouseApi.Models;

namespace WarehouseApi.Services;

public interface IStockService
{
    Task AdjustStockAsync(string sku, string warehouseCode, int quantity, string reasonCode);
    Task<StockItemDto?> GetStockItemAsync(string sku);
}
