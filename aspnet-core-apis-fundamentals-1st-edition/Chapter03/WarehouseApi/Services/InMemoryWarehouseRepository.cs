public class InMemoryWarehouseRepository : IWarehouseRepository
{
    private readonly Dictionary<string, int> _stock = new();
    private readonly object _lock = new();

    public Task<int> GetOnHandQuantityAsync(string sku, string warehouseCode)
    {
        var key = $"{sku}:{warehouseCode}";
        lock (_lock)
        {
            return Task.FromResult(_stock.TryGetValue(key, out var qty) ? qty : 0);
        }
    }

    public Task UpdateStockAsync(string sku, string warehouseCode, int quantity)
    {
        var key = $"{sku}:{warehouseCode}";
        lock (_lock)
        {
            _stock[key] = quantity;
        }
        return Task.CompletedTask;
    }
}
