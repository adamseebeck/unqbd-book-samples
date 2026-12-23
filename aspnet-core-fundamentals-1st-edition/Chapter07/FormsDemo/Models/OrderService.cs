public interface IOrderService
{
    Task<bool> IsCustomerActiveAsync(int customerId);
}

// Stands in for a database lookup: customer 999 is suspended
public class OrderService : IOrderService
{
    public Task<bool> IsCustomerActiveAsync(int customerId) => Task.FromResult(customerId != 999);
}
