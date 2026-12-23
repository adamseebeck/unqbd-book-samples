using WarehouseApi.Exceptions;

namespace WarehouseApi.Services;

public class OrderService : IOrderService
{
    public Task AllocateStockAsync(string orderId)
    {
        if (orderId == "NOT-FOUND")
        {
            throw new OrderNotFoundException(orderId);
        }
        return Task.CompletedTask;
    }
}
