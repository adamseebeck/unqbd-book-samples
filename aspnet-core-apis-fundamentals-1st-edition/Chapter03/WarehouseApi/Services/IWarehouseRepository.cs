public interface IWarehouseRepository
{
    Task<int> GetOnHandQuantityAsync(string sku, string warehouseCode);
    Task UpdateStockAsync(string sku, string warehouseCode, int quantity);
}
