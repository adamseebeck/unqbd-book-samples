public class EfOrderService : IOrderService
{
    private readonly WarehouseDbContext _context;
    private readonly IInventoryService _inventoryService;

    public EfOrderService(WarehouseDbContext context, IInventoryService inventoryService)
    {
        _context = context;
        _inventoryService = inventoryService;
    }

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (order.Lines.Count == 0)
        {
            throw new InvalidOperationException("Order must contain at least one line item");
        }

        if (!string.IsNullOrEmpty(order.FulfillmentWarehouseCode))
        {
            var warehouse = await _context.Warehouses.FindAsync(new object[] { order.FulfillmentWarehouseCode }, cancellationToken)
                ?? throw new InvalidOperationException("Fulfillment warehouse not found");

            if (warehouse.Status != OperationalStatus.Active)
            {
                throw new InvalidOperationException("Fulfillment warehouse is not active");
            }
        }

        // Undo every reservation if a later line fails
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        // The same product order in every request prevents deadlocks
        foreach (var line in order.Lines.OrderBy(l => l.ProductSku))
        {
            if (line.RequestedQuantity <= 0)
            {
                throw new InvalidOperationException($"Quantity must be positive for {line.ProductSku}");
            }

            var product = await _context.Products.FindAsync(new object[] { line.ProductSku }, cancellationToken)
                ?? throw new InvalidOperationException($"Product {line.ProductSku} not found");

            if (!product.IsActive)
            {
                throw new InvalidOperationException($"Product {line.ProductSku} is not active");
            }

            if (!string.IsNullOrEmpty(order.FulfillmentWarehouseCode))
            {
                await _inventoryService.ReserveStockAsync(line.ProductSku, order.FulfillmentWarehouseCode, line.RequestedQuantity, cancellationToken);
                line.ReservedQuantity = line.RequestedQuantity;
            }
        }

        order.CreatedDate = DateTime.UtcNow;
        order.Status = OrderStatus.Pending;

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return order;
    }

    public async Task UpdateStatusAsync(Guid orderId, OrderStatus newStatus, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders.FindAsync(new object[] { orderId }, cancellationToken)
            ?? throw new InvalidOperationException("Order not found");

        ValidateStateTransition(order.Status, newStatus);

        order.Status = newStatus;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("Order was modified by another transaction. Retry the operation.");
        }
    }

    private static void ValidateStateTransition(OrderStatus current, OrderStatus next)
    {
        var validTransitions = new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Pending] = new[] { OrderStatus.Allocated, OrderStatus.Cancelled },
            [OrderStatus.Allocated] = new[] { OrderStatus.Fulfilled, OrderStatus.Cancelled },
            [OrderStatus.Fulfilled] = Array.Empty<OrderStatus>(),
            [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
        };

        if (!validTransitions[current].Contains(next))
        {
            throw new InvalidOperationException($"Cannot transition from {current} to {next}");
        }
    }
}
