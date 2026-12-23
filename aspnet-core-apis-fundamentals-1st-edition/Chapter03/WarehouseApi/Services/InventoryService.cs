public class InventoryService : IInventoryService
{
    private readonly IWarehouseRepository _repository;

    public InventoryService(IWarehouseRepository repository)
    {
        _repository = repository;
    }

    public Task<int> GetStockQuantityAsync(string sku, string warehouseCode)
    {
        return _repository.GetOnHandQuantityAsync(sku, warehouseCode);
    }

    public async Task<bool> IsAvailableAsync(string sku, string warehouseCode, int quantity)
    {
        var onHand = await _repository.GetOnHandQuantityAsync(sku, warehouseCode);
        return onHand >= quantity;
    }
}
