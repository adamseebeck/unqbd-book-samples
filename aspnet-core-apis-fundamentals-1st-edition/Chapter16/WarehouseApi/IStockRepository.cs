public interface IStockRepository
{
    Task<StockItem?> GetByProductAndWarehouseAsync(
        string sku, string warehouseCode, CancellationToken ct = default);
    Task UpdateAsync(StockItem item, CancellationToken ct = default);
}
