using AdventureWorks.Core.Interfaces;
using AdventureWorks.Core.Models;
using AdventureWorks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Repositories;

public class OrderRepository(AdventureWorksDbContext context) : IOrderRepository
{
    public async Task AddAsync(Order order)
    {
        context.Orders.Add(order);
        await context.SaveChangesAsync();
    }

    public Task<Order?> GetByIdAsync(int id) =>
        context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);

    public async Task<bool> DeleteAsync(int id)
    {
        var order = await context.Orders.FindAsync(id);
        if (order is null)
            return false;

        context.Orders.Remove(order);
        await context.SaveChangesAsync();
        return true;
    }
}
