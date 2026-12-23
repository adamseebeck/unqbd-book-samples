public interface IOrderService
{
    Task<OrderStatus?> GetOrderStatusAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task MarkAsShippedAsync(Guid orderId, string trackingNumber, CancellationToken cancellationToken = default);
    Task<AllocationResult> AllocateOrderAsync(Guid orderId, string warehouseCode, CancellationToken cancellationToken = default);
}

public enum OrderStatus { Pending, Allocated, Shipped, Cancelled }
public record AllocationResult(bool IsFailure, string? Error);
