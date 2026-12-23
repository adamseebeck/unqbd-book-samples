using System.Collections.Concurrent;
using WarehouseApi.Contracts;

namespace WarehouseApi.Services;

public class WarehouseService : IWarehouseService
{
    private readonly ConcurrentDictionary<int, WarehouseResponse> _warehouses = new();
    private int _nextId = 1;

    public WarehouseService()
    {
        var wh1 = new WarehouseResponse(_nextId++, "WH-001", "North Distribution Center", "Chicago, IL", true);
        var wh2 = new WarehouseResponse(_nextId++, "WH-002", "South Fulfillment Hub", "Atlanta, GA", true);
        _warehouses[wh1.Id] = wh1;
        _warehouses[wh2.Id] = wh2;
    }

    public Task<WarehouseResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        _warehouses.TryGetValue(id, out var warehouse);
        return Task.FromResult(warehouse);
    }

    public Task<IEnumerable<WarehouseResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IEnumerable<WarehouseResponse>>(_warehouses.Values.ToList());
    }
}
