public interface IInventoryService
{
    Task<int> GetStockQuantityAsync(string sku, string warehouseCode);
    Task<bool> IsAvailableAsync(string sku, string warehouseCode, int quantity);
}
