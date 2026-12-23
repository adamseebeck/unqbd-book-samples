using System.Collections.Concurrent;

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public Task SaveAsync(Order order) => Task.FromResult(_orders[order.Id] = order);
    public Task<Order?> GetByIdAsync(Guid id) => Task.FromResult(_orders.GetValueOrDefault(id));
}
