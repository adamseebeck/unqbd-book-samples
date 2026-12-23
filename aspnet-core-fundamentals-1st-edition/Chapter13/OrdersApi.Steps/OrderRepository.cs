using System.Collections.Concurrent;

public interface IOrderRepository
{
    Task<(IReadOnlyList<OrderDto> Items, int TotalCount)> GetPagedAsync(
        int pageNumber, int pageSize, string? sortBy, string? sortDirection, CancellationToken ct);
    Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken ct);
    Task<OrderDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(OrderDto order, CancellationToken ct);
    Task UpdateAsync(OrderDto order, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

// In-memory storage keeps the example self-contained. Replace it with an EF Core repository (Chapter 11).
public class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<Guid, OrderDto> _orders = new();

    public Task<(IReadOnlyList<OrderDto> Items, int TotalCount)> GetPagedAsync(
        int pageNumber, int pageSize, string? sortBy, string? sortDirection, CancellationToken ct)
    {
        var descending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        IEnumerable<OrderDto> query = sortBy?.ToLowerInvariant() switch
        {
            "customername" => descending
                ? _orders.Values.OrderByDescending(o => o.CustomerName)
                : _orders.Values.OrderBy(o => o.CustomerName),
            _ => descending
                ? _orders.Values.OrderByDescending(o => o.OrderDate)
                : _orders.Values.OrderBy(o => o.OrderDate)
        };

        IReadOnlyList<OrderDto> items = query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult((items, _orders.Count));
    }

    public Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<OrderDto>>(_orders.Values.OrderBy(o => o.OrderDate).ToList());

    public Task<OrderDto?> GetByIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(_orders.GetValueOrDefault(id));

    public Task AddAsync(OrderDto order, CancellationToken ct)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(OrderDto order, CancellationToken ct)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken ct)
    {
        _orders.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
