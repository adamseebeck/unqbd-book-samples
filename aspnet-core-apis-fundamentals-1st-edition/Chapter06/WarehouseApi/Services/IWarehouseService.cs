using WarehouseApi.Contracts;

namespace WarehouseApi.Services;

public interface IWarehouseService
{
    Task<WarehouseResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<WarehouseResponse>> GetAllAsync(CancellationToken cancellationToken = default);
}
