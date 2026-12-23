using Microsoft.EntityFrameworkCore;
using RetailInventory.Data.Context;
using RetailInventory.Domain.Entities;

namespace RetailInventory.Api.Services;

public class OrderQueryService
{
    private readonly RetailDbContext _context;

    public OrderQueryService(RetailDbContext context)
    {
        _context = context;
    }

    // Eager loading for order details page
    public async Task<Order?> GetOrderWithDetailsAsync(int orderId)
    {
        return await _context.Orders
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .ThenInclude(p => p.ProductCategories)
            .ThenInclude(pc => pc.Category)
            .FirstOrDefaultAsync(o => o.Id == orderId);
    }

    // Explicit loading for conditional data access
    public async Task<decimal> CalculateOrderTotalAsync(int orderId)
    {
        var order = await _context.Orders
            .FirstAsync(o => o.Id == orderId);

        await _context.Entry(order)
            .Collection(o => o.OrderItems)
            .LoadAsync();

        return order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);
    }

    // Projection avoiding full entity loading
    public async Task<List<OrderSummaryDto>> GetRecentOrdersAsync()
    {
        return await _context.Orders
            .Where(o => o.OrderDate > DateTime.UtcNow.AddDays(-30))
            .Select(o => new OrderSummaryDto
            {
                OrderId = o.Id,
                OrderDate = o.OrderDate,
                ItemCount = o.OrderItems.Count,
                TotalAmount = o.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice)
            })
            .ToListAsync();
    }
}

public class OrderSummaryDto
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public int ItemCount { get; set; }
    public decimal TotalAmount { get; set; }
}
