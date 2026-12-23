namespace WarehouseApi.Services;

public interface IInventoryService
{
    Task<IEnumerable<InventoryItem>> GetInventoryAsync(string warehouseCode, string? skuFilter);
}
