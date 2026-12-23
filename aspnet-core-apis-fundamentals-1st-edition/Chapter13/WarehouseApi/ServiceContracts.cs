using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

public interface IInventoryService
{
    Task<StockAdjustmentResult> AdjustStockAsync(StockAdjustmentRequest request, CancellationToken ct);
    Task<IEnumerable<StockItemDto>> GetStockAsync(int warehouseId, CancellationToken ct);
}

public interface IOrderService
{
    Task<OrderResult> CreateOrderAsync(CreateOrderRequest request, string clientId);
    Task<OrderResult?> GetOrderAsync(int orderId);
}

public class InventoryService : IInventoryService
{
    public Task<StockAdjustmentResult> AdjustStockAsync(StockAdjustmentRequest request, CancellationToken ct)
        => Task.FromResult(new StockAdjustmentResult(1, request.WarehouseId, request.Sku, request.Quantity));

    public Task<IEnumerable<StockItemDto>> GetStockAsync(int warehouseId, CancellationToken ct)
        => Task.FromResult<IEnumerable<StockItemDto>>(
            [new StockItemDto("ELEC-0001", "Wireless Mouse", 100, 5)]);
}

public class OrderService : IOrderService
{
    private static readonly ConcurrentDictionary<int, OrderResult> Orders = new();
    private static int _lastId;

    public Task<OrderResult> CreateOrderAsync(CreateOrderRequest request, string clientId)
    {
        var order = new OrderResult(
            Interlocked.Increment(ref _lastId), request.CustomerReference, "Pending", clientId);
        Orders[order.Id] = order;
        return Task.FromResult(order);
    }

    public Task<OrderResult?> GetOrderAsync(int orderId)
        => Task.FromResult(Orders.GetValueOrDefault(orderId));
}

public record StockAdjustmentRequest(int WarehouseId, string Sku, int Quantity, string Reason);
public record StockAdjustmentResult(int Id, int WarehouseId, string Sku, int AdjustedQuantity);
public record StockItemDto(string Sku, string ProductName, int OnHand, int Reserved);
public record CreateWarehouseRequest(string Code, string Name, string Location);
public record WarehouseDto(int Id, string Code, string Name, string Location);
public record CreateAdjustmentRequest(int ProductId, int Quantity, string ReasonCode);
public record StockAdjustmentDto(int Id, int WarehouseId, string ProductSku, int Quantity);
public record CreateOrderRequest(string CustomerReference, IEnumerable<OrderLineRequest> Lines);
public record OrderLineRequest(string Sku, int Quantity);
public record OrderResult(int Id, string CustomerReference, string Status, string ClientId);

public class WarehouseDbContext : DbContext
{
    public WarehouseDbContext(DbContextOptions<WarehouseDbContext> options) : base(options) { }
}
