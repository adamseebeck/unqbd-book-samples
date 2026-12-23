using Microsoft.EntityFrameworkCore;

public class StockRepository : IStockRepository
{
    private readonly WarehouseDbContext _db;

    public StockRepository(WarehouseDbContext db)
    {
        _db = db;
    }

    public Task<StockItem?> GetByProductAndWarehouseAsync(
        string sku, string warehouseCode, CancellationToken ct = default) =>
        _db.StockItems.FirstOrDefaultAsync(
            s => s.ProductSku == sku && s.WarehouseCode == warehouseCode, ct);

    public Task UpdateAsync(StockItem item, CancellationToken ct = default)
    {
        _db.StockItems.Update(item);
        return Task.CompletedTask;
    }
}
