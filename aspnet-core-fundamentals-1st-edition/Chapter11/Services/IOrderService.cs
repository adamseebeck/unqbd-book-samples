public interface IOrderService
{
    Task<OrderResult> CreateOrderAsync(
        Guid customerId,
        IEnumerable<OrderItemDto> items,
        CancellationToken cancellationToken = default);

    Task<Order?> GetOrderByIdAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);

    Task<bool> CancelOrderAsync(
        Guid orderId,
        string reason,
        CancellationToken cancellationToken = default);
}
