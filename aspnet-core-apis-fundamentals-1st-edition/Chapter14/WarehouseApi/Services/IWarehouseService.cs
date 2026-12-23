namespace WarehouseApi.Services;

public interface IWarehouseService
{
    Task<bool> IsHealthyAsync(string code);
}
