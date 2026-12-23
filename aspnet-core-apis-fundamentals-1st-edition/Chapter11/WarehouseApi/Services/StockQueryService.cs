public class StockQueryService : IStockQueryService
{
    private readonly WarehouseDbContext _context;

    public StockQueryService(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<StockListItem>> QueryAsync(
        StockQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StockItems
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Sku))
        {
            query = query.Where(s => s.Product.Sku == filter.Sku);
        }

        if (!string.IsNullOrWhiteSpace(filter.WarehouseCode))
        {
            query = query.Where(s => s.Warehouse.Code == filter.WarehouseCode);
        }

        if (filter.BelowReorderThreshold == true)
        {
            query = query.Where(s => s.OnHand <= s.ReorderThreshold);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(s => s.Product.Sku)
            .ThenBy(s => s.Warehouse.Code)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(s => new StockListItem(
                s.Product.Sku,
                s.Product.Name,
                s.Warehouse.Code,
                s.OnHand,
                s.Reserved,
                s.OnHand - s.Reserved,
                s.ReorderThreshold))
            .ToListAsync(cancellationToken);

        return new PagedResult<StockListItem>(
            items,
            totalCount,
            filter.PageNumber,
            filter.PageSize);
    }
}
