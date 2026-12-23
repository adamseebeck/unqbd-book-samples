namespace WarehouseApi.Services;

public interface IOrderService
{
    Task<OrderDetail?> GetByIdAsync(Guid orderId);
}
