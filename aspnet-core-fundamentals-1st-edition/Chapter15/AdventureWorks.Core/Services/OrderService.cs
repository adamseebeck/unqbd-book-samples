using AdventureWorks.Core.Interfaces;
using AdventureWorks.Core.Models;

namespace AdventureWorks.Core.Services;

public class OrderService(IOrderRepository orders, IInventoryService inventory)
{
    public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
    {
        foreach (var item in request.Items)
        {
            if (!await inventory.CheckAvailabilityAsync(item.ProductId, item.Quantity))
                throw new InsufficientInventoryException(item.ProductId);
        }

        var order = new Order
        {
            CustomerId = request.CustomerId,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            Items = request.Items
                .Select(i => new OrderItem { ProductId = i.ProductId, Quantity = i.Quantity })
                .ToList()
        };

        await orders.AddAsync(order);
        return order;
    }

    public Task<Order?> GetOrderAsync(int id) => orders.GetByIdAsync(id);

    public Task<bool> DeleteOrderAsync(int id) => orders.DeleteAsync(id);
}
