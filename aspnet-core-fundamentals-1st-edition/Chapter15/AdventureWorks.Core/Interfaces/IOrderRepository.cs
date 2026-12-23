using AdventureWorks.Core.Models;

namespace AdventureWorks.Core.Interfaces;

public interface IOrderRepository
{
    Task AddAsync(Order order);
    Task<Order?> GetByIdAsync(int id);
    Task<bool> DeleteAsync(int id);
}
