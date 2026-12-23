using System.Collections.Concurrent;

public class InMemoryOrderService : IOrderService
{
    private readonly ConcurrentDictionary<Guid, OrderStatus> _orders = new()
    {
        [Guid.Parse("11111111-1111-1111-1111-111111111111")] = OrderStatus.Pending,
        [Guid.Parse("22222222-2222-2222-2222-222222222222")] = OrderStatus.Pending,
        [Guid.Parse("33333333-3333-3333-3333-333333333333")] = OrderStatus.Pending
    };

    public Task<OrderStatus?> GetOrderStatusAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OrderStatus?>(_orders.TryGetValue(orderId, out var status) ? status : null);

    public Task MarkAsShippedAsync(Guid orderId, string trackingNumber, CancellationToken cancellationToken = default)
    {
        _orders[orderId] = OrderStatus.Shipped;
        return Task.CompletedTask;
    }

    public Task<AllocationResult> AllocateOrderAsync(Guid orderId, string warehouseCode, CancellationToken cancellationToken = default)
    {
        var allocated = _orders.TryUpdate(orderId, OrderStatus.Allocated, OrderStatus.Pending);
        return Task.FromResult(new AllocationResult(!allocated, allocated ? null : "Order not found or not pending."));
    }
}
