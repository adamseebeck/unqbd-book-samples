using WarehouseApi.Contracts;
using WarehouseApi.Mappings;
using WarehouseApi.Models;
using WarehouseApi.Persistence;

namespace WarehouseApi.Services;

public class OrderService : IOrderService
{
    private readonly InMemoryWarehouseStore _store;
    private readonly IInventoryService _inventoryService;

    public OrderService(InMemoryWarehouseStore store, IInventoryService inventoryService)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
    }

    public Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = _store.Orders.FirstOrDefault(o => o.Id == orderId);
        return Task.FromResult(order?.ToDto());
    }

    public Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Lines == null || request.Lines.Count == 0)
        {
            throw new InvalidOperationException("Order must contain at least one line item.");
        }

        foreach (var line in request.Lines)
        {
            if (line.Quantity <= 0)
            {
                throw new InvalidOperationException($"Quantity must be positive for SKU {line.Sku}.");
            }

            var product = _store.Products.FirstOrDefault(p => p.Sku == line.Sku);
            if (product == null)
            {
                throw new KeyNotFoundException($"Product {line.Sku} not found.");
            }
            if (!product.IsActive)
            {
                throw new InvalidOperationException($"Product {line.Sku} is not active.");
            }
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerReference = request.CustomerReference,
            Status = OrderStatus.Pending,
            CreatedDate = DateTime.UtcNow,
            Lines = request.Lines.Select(l => new OrderLine
            {
                Id = Guid.NewGuid(),
                Sku = l.Sku,
                RequestedQuantity = l.Quantity,
                ReservedQuantity = 0,
                ShippedQuantity = 0
            }).ToList()
        };

        _store.Orders.Add(order);
        return Task.FromResult(order.ToDto());
    }

    public async Task<OrderDto> AllocateAsync(Guid orderId, string warehouseCode, CancellationToken cancellationToken = default)
    {
        var order = _store.Orders.FirstOrDefault(o => o.Id == orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order {orderId} not found.");
        }

        if (order.Status != OrderStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot allocate order in status {order.Status}.");
        }

        var reservedLines = new List<OrderLine>();
        try
        {
            foreach (var line in order.Lines)
            {
                await _inventoryService.ReserveStockAsync(warehouseCode, line.Sku, line.RequestedQuantity, cancellationToken);
                line.ReservedQuantity = line.RequestedQuantity;
                reservedLines.Add(line);
            }

            order.Status = OrderStatus.Allocated;
            order.FulfillmentWarehouse = warehouseCode;

            return order.ToDto();
        }
        catch
        {
            foreach (var line in reservedLines)
            {
                var stockItem = _store.StockItems.FirstOrDefault(s =>
                    s.WarehouseCode == warehouseCode && s.Sku == line.Sku);
                if (stockItem != null)
                {
                    stockItem.Reserved -= line.ReservedQuantity;
                    line.ReservedQuantity = 0;
                }
            }
            throw;
        }
    }

    public Task<OrderDto> FulfillAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = _store.Orders.FirstOrDefault(o => o.Id == orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order {orderId} not found.");
        }

        if (order.Status != OrderStatus.Allocated)
        {
            throw new InvalidOperationException($"Cannot fulfill order in status {order.Status}.");
        }

        if (string.IsNullOrEmpty(order.FulfillmentWarehouse))
        {
            throw new InvalidOperationException("Order has no fulfillment warehouse assigned.");
        }

        foreach (var line in order.Lines)
        {
            var stockItem = _store.StockItems.FirstOrDefault(s =>
                s.WarehouseCode == order.FulfillmentWarehouse && s.Sku == line.Sku);

            if (stockItem == null)
            {
                throw new KeyNotFoundException($"Stock item not found for {line.Sku} in {order.FulfillmentWarehouse}.");
            }

            if (stockItem.Reserved < line.ReservedQuantity)
            {
                throw new InvalidOperationException($"Reserved quantity mismatch for {line.Sku}. Expected: {line.ReservedQuantity}, Reserved: {stockItem.Reserved}");
            }

            stockItem.OnHand -= line.ReservedQuantity;
            stockItem.Reserved -= line.ReservedQuantity;
            line.ShippedQuantity = line.ReservedQuantity;
        }

        order.Status = OrderStatus.Fulfilled;
        return Task.FromResult(order.ToDto());
    }

    public Task CancelAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = _store.Orders.FirstOrDefault(o => o.Id == orderId);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order {orderId} not found.");
        }

        if (order.Status == OrderStatus.Fulfilled || order.Status == OrderStatus.Cancelled)
        {
            throw new InvalidOperationException($"Cannot cancel order in status {order.Status}.");
        }

        if (order.Status == OrderStatus.Allocated)
        {
            foreach (var line in order.Lines)
            {
                var stockItem = _store.StockItems.FirstOrDefault(s =>
                    s.WarehouseCode == order.FulfillmentWarehouse && s.Sku == line.Sku);

                if (stockItem != null)
                {
                    stockItem.Reserved -= line.ReservedQuantity;
                    line.ReservedQuantity = 0;
                }
            }
        }

        order.Status = OrderStatus.Cancelled;
        return Task.CompletedTask;
    }
}
