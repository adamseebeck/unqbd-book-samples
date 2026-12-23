using AdventureWorks.Core.Entities;

namespace AdventureWorks.Core.Interfaces;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id);
}
