namespace WarehouseApi.Services;

public interface IOrderService
{
    Task AllocateStockAsync(string orderId);
}
