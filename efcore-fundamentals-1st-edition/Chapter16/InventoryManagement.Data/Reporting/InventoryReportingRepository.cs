using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Data.Reporting;

public class InventoryReportingRepository
{
    private readonly InventoryDbContext _context;
    private readonly ILogger<InventoryReportingRepository> _logger;

    public InventoryReportingRepository(
        InventoryDbContext context,
        ILogger<InventoryReportingRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<InventoryReportDto>> GetLowStockReportAsync(
        int threshold)
    {
        return await _context.Products
            .AsNoTracking()
            .Where(p => p.StockQuantity <= threshold)
            .Select(p => new InventoryReportDto
            {
                Sku = p.Sku,
                ProductName = p.Name,
                CurrentStock = p.StockQuantity,
                ReorderPoint = p.ReorderPoint
            })
            .ToListAsync();
    }

    public async Task<List<ProductMovementDto>> GetInventoryMovementsAsync(
        DateTime startDate,
        DateTime endDate)
    {
        return await _context.InventoryTransactions
            .AsNoTracking()
            .Where(t => t.TransactionDate >= startDate &&
                       t.TransactionDate <= endDate)
            .OrderByDescending(t => t.TransactionDate)
            .Select(t => new ProductMovementDto
            {
                TransactionId = t.Id,
                Sku = t.Product.Sku,
                Quantity = t.Quantity,
                TransactionType = t.Type
            })
            .ToListAsync();
    }

    public async Task<Product?> FindProductBySkuAsync(string sku)
    {
        return await CompiledQueries.GetProductBySkuAsync(_context, sku);
    }

    public async Task<List<Product>> GetCategoryCatalogAsync(
        int categoryId,
        int pageSize)
    {
        var products = new List<Product>();

        await foreach (var product in
            CompiledQueries.GetProductsByCategoryAsync(
                _context, categoryId, pageSize))
        {
            products.Add(product);
        }

        return products;
    }

    public async Task ApplySeasonalPricingAsync(
        int categoryId,
        decimal percentageIncrease)
    {
        var multiplier = 100 + percentageIncrease;

        await _context.Products
            .Where(p => p.CategoryId == categoryId)
            .ExecuteUpdateAsync(setters => setters
                // Divide in the database: EF Core rounds the parameter
                // to two decimals, like the Price column
                .SetProperty(p => p.Price,
                    p => p.Price * multiplier / 100)
                .SetProperty(p => p.LastPriceUpdate,
                    p => DateTime.UtcNow));
    }

    public async Task PurgeOldAuditLogsAsync(int retentionDays)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(retentionDays);

        var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);

        var deletedCount = await _context.InventoryAuditLogs
            .Where(log => log.Timestamp < cutoffDate)
            .ExecuteDeleteAsync();

        _logger.LogInformation(
            "Purged {Count} audit logs older than {Date}",
            deletedCount,
            cutoffDate);
    }

    public async Task<Order?> GetOrderWithDetailsAsync(int orderId)
    {
        return await _context.Orders
            .AsSplitQuery()
            .Include(o => o.Customer)
            .Include(o => o.ShippingAddress)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                    .ThenInclude(p => p.Category)
            .Include(o => o.PaymentDetails)
            .FirstOrDefaultAsync(o => o.Id == orderId);
    }

    public async Task<List<Product>> GetCriticalStockItemsAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .TagWith("InventoryCheck: CriticalStockQuery")
            .Where(p => p.StockQuantity <= p.ReorderPoint)
            .ToListAsync();
    }

    public async Task UpdateInventoryLevelsAsync(
        int productId,
        int adjustment)
    {
        await _context.Products
            .Where(p => p.Id == productId)
            .TagWith("InventoryUpdate: StockAdjustment")
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.StockQuantity,
                    p => p.StockQuantity + adjustment));
    }

}
