public class EfInventoryService : IInventoryService
{
    private readonly WarehouseDbContext _context;
    private static readonly string[] ValidReasonCodes = { "RECEIPT", "DAMAGE", "CORRECTION", "CYCLE_COUNT", "RETURN" };

    public EfInventoryService(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task<StockItem?> GetStockAsync(string productSku, string warehouseCode, CancellationToken cancellationToken = default)
    {
        return await _context.StockItems
            .AsNoTracking()
            .FirstOrDefaultAsync(si => si.ProductSku == productSku && si.WarehouseCode == warehouseCode, cancellationToken);
    }

    public async Task ReserveStockAsync(string productSku, string warehouseCode, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            throw new InvalidOperationException("Quantity must be positive");
        }

        var stockItem = await _context.StockItems
            .FirstOrDefaultAsync(si => si.ProductSku == productSku && si.WarehouseCode == warehouseCode, cancellationToken)
            ?? throw new InvalidOperationException("Stock item not found");

        if (stockItem.OnHand - stockItem.Reserved < quantity)
        {
            throw new InvalidOperationException("Insufficient stock available");
        }

        stockItem.Reserved += quantity;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("Stock was modified by another transaction. Retry the operation.");
        }
    }

    public async Task AdjustStockAsync(StockAdjustment adjustment, CancellationToken cancellationToken = default)
    {
        if (!ValidReasonCodes.Contains(adjustment.ReasonCode.ToUpperInvariant()))
        {
            throw new InvalidOperationException($"Invalid reason code. Valid codes: {string.Join(", ", ValidReasonCodes)}");
        }

        var stockItem = await _context.StockItems.FindAsync(new object[] { adjustment.StockItemId }, cancellationToken)
            ?? throw new InvalidOperationException("Stock item not found");

        var newQuantity = stockItem.OnHand + adjustment.QuantityChange;
        if (newQuantity < stockItem.Reserved)
        {
            throw new InvalidOperationException("Adjustment would reduce stock below the reserved quantity");
        }

        stockItem.OnHand = newQuantity;
        adjustment.AdjustedAt = DateTime.UtcNow;
        _context.StockAdjustments.Add(adjustment);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("Stock was modified by another transaction. Retry the operation.");
        }
    }
}
