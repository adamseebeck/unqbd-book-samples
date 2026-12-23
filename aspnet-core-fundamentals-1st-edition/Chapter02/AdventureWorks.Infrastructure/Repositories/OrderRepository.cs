using AdventureWorks.Core.Entities;
using AdventureWorks.Core.Interfaces;
using AdventureWorks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Repositories;

public class OrderRepository(ApplicationDbContext context) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(int id)
    {
        return await context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
    }
}
