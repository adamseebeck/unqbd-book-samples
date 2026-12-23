public class FakeStockRepository : IStockRepository
{
    private readonly List<StockItem> _items = new();

    public Task<StockItem?> GetByProductAndWarehouseAsync(
        string sku, string warehouseCode, CancellationToken ct = default)
    {
        var item = _items.FirstOrDefault(i =>
            i.ProductSku == sku && i.WarehouseCode == warehouseCode);
        return Task.FromResult(item);
    }

    public Task UpdateAsync(StockItem item, CancellationToken ct = default)
    {
        var existing = _items.FirstOrDefault(i => i.Id == item.Id);
        if (existing != null)
        {
            _items.Remove(existing);
        }
        _items.Add(item);
        return Task.CompletedTask;
    }

    public void Seed(StockItem item) => _items.Add(item);
}
