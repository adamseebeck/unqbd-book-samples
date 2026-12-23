public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<OrderService> _logger;

    public OrderService(IUnitOfWork unitOfWork, ILogger<OrderService> logger)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<OrderResult> CreateOrderAsync(
        Guid customerId,
        IEnumerable<OrderItemDto> items,
        CancellationToken cancellationToken = default)
    {
        if (!items.Any())
            throw new ArgumentException("Order must contain at least one item", nameof(items));

        var orderItems = new List<OrderItem>();

        foreach (var item in items)
        {
            var product = await _unitOfWork.Products.GetByIdAsync(item.ProductId, cancellationToken)
                ?? throw new ArgumentException($"Unknown product {item.ProductId}", nameof(items));

            orderItems.Add(new OrderItem(product.Id, product.Name, item.Quantity, product.Price));
        }

        var order = new Order(customerId, orderItems);

        _unitOfWork.Orders.Add(order);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new OrderResult(order.Id, order.CreatedAt);
    }

    public Task<Order?> GetOrderByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return _unitOfWork.Orders.GetByIdAsync(orderId, cancellationToken);
    }

    public async Task<bool> CancelOrderAsync(
        Guid orderId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var order = await _unitOfWork.Orders.GetByIdAsync(orderId, cancellationToken);

        if (order is null)
            return false;

        order.Cancel(reason);
        _unitOfWork.Orders.Update(order);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> ProcessOrderWithInventoryAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(orderId, cancellationToken);
            if (order is null)
                return false;

            // Business logic: update order status and inventory atomically
            order.StartProcessing();
            _unitOfWork.Orders.Update(order);

            // Simulate inventory update (would use IInventoryRepository in real implementation)
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
