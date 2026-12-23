using InventoryManagement.Data;
using InventoryManagement.Data.Reporting;
using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Application;

public class InventoryOptimizationService
{
    private readonly InventoryDbContext _context;
    private readonly ILogger<InventoryOptimizationService> _logger;

    public InventoryOptimizationService(
        InventoryDbContext context,
        ILogger<InventoryOptimizationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    // High-frequency lookup using compiled query
    public async Task<Product?> QuickLookupBySkuAsync(string sku)
    {
        return await CompiledQueries.GetProductBySkuAsync(_context, sku);
    }

    // Read-only reporting with AsNoTracking
    public async Task<InventoryDashboardDto> GetDashboardDataAsync()
    {
        var lowStockItems = await _context.Products
            .AsNoTracking()
            .TagWith("Dashboard: LowStockQuery")
            .Where(p => p.StockQuantity <= p.ReorderPoint)
            .Select(p => new LowStockItemDto
            {
                Sku = p.Sku,
                Name = p.Name,
                Stock = p.StockQuantity
            })
            .ToListAsync();

        var recentOrders = await _context.Orders
            .AsNoTracking()
            .TagWith("Dashboard: RecentOrders")
            .Where(o => o.OrderDate >= DateTime.UtcNow.AddDays(-7))
            .Select(o => new RecentOrderDto
            {
                OrderId = o.Id,
                Total = o.TotalAmount,
                ItemCount = o.OrderItems.Count
            })
            .ToListAsync();

        return new InventoryDashboardDto
        {
            LowStockItems = lowStockItems,
            RecentOrders = recentOrders
        };
    }

    // Complex retrieval with query splitting
    public async Task<OrderDetailDto?> GetOrderDetailsAsync(int orderId)
    {
        var order = await _context.Orders
            .AsSplitQuery()
            .AsNoTracking()
            .TagWith("OrderDetails: FullRetrieval")
            .Include(o => o.Customer)
            .Include(o => o.ShippingAddress)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .Include(o => o.PaymentDetails)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null) return null;

        return new OrderDetailDto
        {
            OrderId = order.Id,
            CustomerName = order.Customer.Name,
            ShippingAddress = order.ShippingAddress?.Street ?? string.Empty,
            Items = order.OrderItems.Select(oi => new OrderLineDto
            {
                ProductName = oi.Product.Name,
                Quantity = oi.Quantity,
                UnitPrice = oi.UnitPrice
            }).ToList()
        };
    }

    // Bulk price update without loading entities
    public async Task<int> ApplyCategoryDiscountAsync(
        int categoryId,
        decimal discountPercent)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(discountPercent, 100);

        var multiplier = 100 - discountPercent;

        var affected = await _context.Products
            .Where(p => p.CategoryId == categoryId && p.IsActive)
            .TagWith("BulkOperation: CategoryDiscount")
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Price,
                    p => p.Price * multiplier / 100)
                .SetProperty(p => p.LastModified,
                    p => DateTime.UtcNow));

        _logger.LogInformation(
            "Applied {Discount}% discount to {Count} products in category {CategoryId}",
            discountPercent,
            affected,
            categoryId);

        return affected;
    }

    // Bulk cleanup of aged data
    public async Task<int> CleanupOldTransactionsAsync(int daysToRetain)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(daysToRetain);

        var cutoff = DateTime.UtcNow.AddDays(-daysToRetain);

        return await _context.InventoryTransactions
            .Where(t => t.TransactionDate < cutoff && t.IsArchived)
            .TagWith("Maintenance: TransactionCleanup")
            .ExecuteDeleteAsync();
    }
}
