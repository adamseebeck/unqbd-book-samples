public interface IInventoryService
{
    Task<StockItem?> GetStockAsync(string productSku, string warehouseCode, CancellationToken cancellationToken = default);
    Task ReserveStockAsync(string productSku, string warehouseCode, int quantity, CancellationToken cancellationToken = default);
    Task AdjustStockAsync(StockAdjustment adjustment, CancellationToken cancellationToken = default);
}
