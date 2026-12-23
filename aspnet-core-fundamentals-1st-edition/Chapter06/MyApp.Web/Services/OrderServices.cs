using System.Collections.Concurrent;
using MyApp.Web.Models;

namespace MyApp.Web.Services;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id);

    // Changes the status only if it is still the expected one, and says whether it did.
    // With a database, do this in one UPDATE that also checks the current status.
    Task<bool> TryChangeStatusAsync(int id, string from, string to);
}

public record RefundResult(bool Success, string ErrorMessage = "");

public interface IPaymentGateway
{
    Task<RefundResult> ProcessRefundAsync(int orderId);
}

// In-memory store, so the page runs without a database
public class OrderRepository : IOrderRepository
{
    private readonly Lock _lock = new();

    private readonly ConcurrentDictionary<int, Order> _orders = new()
    {
        [1] = new Order
        {
            Id = 1, Status = "Pending", Total = 1299.00m,
            Customer = new Customer { Id = 1, Name = "Ana Ruiz" },
            Items = [new OrderItem { ProductName = "Laptop", Quantity = 1, UnitPrice = 1299.00m }]
        },
        [2] = new Order
        {
            Id = 2, Status = "Completed", Total = 1598.00m,
            Customer = new Customer { Id = 2, Name = "Ben Cole" },
            Items = [new OrderItem { ProductName = "Phone", Quantity = 2, UnitPrice = 799.00m }]
        }
    };

    public Task<Order?> GetByIdAsync(int id) =>
        Task.FromResult(_orders.GetValueOrDefault(id));

    public Task<bool> TryChangeStatusAsync(int id, string from, string to)
    {
        lock (_lock)
        {
            if (!_orders.TryGetValue(id, out var order) || order.Status != from)
            {
                return Task.FromResult(false);
            }

            order.Status = to;
            return Task.FromResult(true);
        }
    }
}

// Accepts every refund and moves no money. A real gateway calls your payment provider.
public class PaymentGateway : IPaymentGateway
{
    public Task<RefundResult> ProcessRefundAsync(int orderId) =>
        Task.FromResult(new RefundResult(true));
}
