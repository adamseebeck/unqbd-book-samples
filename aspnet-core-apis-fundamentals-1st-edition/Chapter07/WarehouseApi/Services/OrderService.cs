using WarehouseApi.Contracts;
using WarehouseApi.Models;

namespace WarehouseApi.Services;

public class OrderService : IOrderService
{
    private readonly List<Order> _orders = new();
    private readonly object _ordersLock = new();

    public Task<OrderResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_ordersLock)
        {
            var order = _orders.FirstOrDefault(o => o.Id == id);
            return Task.FromResult(order == null ? null : MapToResponse(order));
        }
    }

    public Task<IReadOnlyList<OrderResponse>> GetOrdersAsync(
        OrderStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        lock (_ordersLock)
        {
            var query = _orders.AsEnumerable();

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            var pagedOrders = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(MapToResponse)
                .ToList();

            return Task.FromResult<IReadOnlyList<OrderResponse>>(pagedOrders);
        }
    }

    public Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerReference))
        {
            throw new ArgumentException("Customer reference is required", nameof(request));
        }

        if (request.Lines == null || request.Lines.Count == 0)
        {
            throw new ArgumentException("Order must contain at least one line item", nameof(request));
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerReference = request.CustomerReference,
            Status = OrderStatus.Pending,
            CreatedDate = DateTime.UtcNow,
            FulfillmentWarehouseCode = request.FulfillmentWarehouseCode,
            Lines = request.Lines.Select(l => new OrderLine
            {
                Id = Guid.NewGuid(),
                Sku = l.Sku,
                RequestedQuantity = l.Quantity,
                ReservedQuantity = 0,
                ShippedQuantity = 0
            }).ToList()
        };

        // Stock reservation logic integrates with EF Core and StockItem entities in Chapter 10

        lock (_ordersLock)
        {
            _orders.Add(order);
        }
        return Task.FromResult(MapToResponse(order));
    }

    public Task<OrderResponse?> UpdateStatusAsync(Guid id, OrderStatus newStatus, CancellationToken cancellationToken)
    {
        lock (_ordersLock)
        {
            var order = _orders.FirstOrDefault(o => o.Id == id);
            if (order == null)
            {
                return Task.FromResult<OrderResponse?>(null);
            }

            if (!IsValidStatusTransition(order.Status, newStatus))
            {
                throw new InvalidOperationException($"Cannot transition from {order.Status} to {newStatus}");
            }

            order.Status = newStatus;
            return Task.FromResult<OrderResponse?>(MapToResponse(order));
        }
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_ordersLock)
        {
            var order = _orders.FirstOrDefault(o => o.Id == id);
            if (order == null)
            {
                return Task.FromResult(false);
            }

            _orders.Remove(order);
            return Task.FromResult(true);
        }
    }

    private static bool IsValidStatusTransition(OrderStatus current, OrderStatus next)
    {
        if (current == next) return true; // Idempotent same-state handling

        return (current, next) switch
        {
            (OrderStatus.Pending, OrderStatus.Allocated) => true,
            (OrderStatus.Pending, OrderStatus.Cancelled) => true,
            (OrderStatus.Allocated, OrderStatus.Fulfilled) => true,
            (OrderStatus.Allocated, OrderStatus.Cancelled) => true,
            _ => false
        };
    }

    private static OrderResponse MapToResponse(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.CustomerReference,
            order.Status,
            order.CreatedDate,
            order.FulfillmentWarehouseCode,
            order.Lines.Select(l => new OrderLineResponse(
                l.Sku,
                l.RequestedQuantity,
                l.ReservedQuantity,
                l.ShippedQuantity
            )).ToList()
        );
    }
}
