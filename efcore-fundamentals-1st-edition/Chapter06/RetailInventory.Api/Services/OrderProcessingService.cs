using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using RetailInventory.Data.Context;
using RetailInventory.Domain.Entities;

namespace RetailInventory.Api.Services;

public class OrderProcessingService
{
    private readonly RetailDbContext _context;
    private readonly ILogger<OrderProcessingService> _logger;

    public OrderProcessingService(
        RetailDbContext context,
        ILogger<OrderProcessingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    // Runs a transaction inside the execution strategy, as in Step 6
    private async Task<T> RunInStrategyAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(() =>
            {
                _context.ChangeTracker.Clear();
                return operation();
            });
        }
        finally
        {
            // A rollback does not undo changes to tracked entities, so drop them
            _context.ChangeTracker.Clear();
        }
    }

    public async Task<OrderResult> ProcessNewOrderAsync(CreateOrderRequest request)
    {
        try
        {
            return await RunInStrategyAsync(() => ProcessNewOrderCoreAsync(request));
        }
        // Outside the execution strategy, so that it can retry a transient failure first
        catch (Exception ex) when (ex is DbUpdateException or RetryLimitExceededException)
        {
            _logger.LogError(ex, "Database error processing order for customer {CustomerId}",
                request.CustomerId);

            return OrderResult.Failure("A database error occurred while processing your order");
        }
    }

    private async Task<OrderResult> ProcessNewOrderCoreAsync(CreateOrderRequest request)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        if (request.Items.Count == 0)
        {
            await transaction.RollbackAsync();
            return OrderResult.Failure("An order needs at least one item");
        }

        var order = new Order
        {
            CustomerId = request.CustomerId,
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending,
            ShippingAddress = request.ShippingAddress
        };

        decimal totalAmount = 0;
        var processedProducts = new HashSet<int>(); // Prevent duplicate line items

        foreach (var itemRequest in request.Items)
        {
            // Detect duplicate products and invalid quantities to prevent inventory errors
            if (itemRequest.Quantity < 1 || !processedProducts.Add(itemRequest.ProductId))
            {
                await transaction.RollbackAsync();
                return OrderResult.Failure(
                    $"Duplicate product or invalid quantity for product {itemRequest.ProductId}");
            }

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == itemRequest.ProductId);

            if (product == null)
            {
                await transaction.RollbackAsync();
                return OrderResult.Failure($"Product {itemRequest.ProductId} not found");
            }

            if (product.StockQuantity < itemRequest.Quantity)
            {
                await transaction.RollbackAsync();
                return OrderResult.Failure(
                    $"Insufficient inventory for {product.Name}. " +
                    $"Available: {product.StockQuantity}, Requested: {itemRequest.Quantity}");
            }

            product.StockQuantity -= itemRequest.Quantity;
            product.LastModified = DateTime.UtcNow;

            var orderItem = new OrderItem
            {
                ProductId = product.Id,
                Quantity = itemRequest.Quantity,
                UnitPrice = product.Price
            };

            order.OrderItems.Add(orderItem);
            totalAmount += orderItem.Quantity * orderItem.UnitPrice;
        }

        order.TotalAmount = totalAmount;

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation(
            "Order {OrderId} created successfully for customer {CustomerId}",
            order.Id,
            request.CustomerId);

        return OrderResult.Success(order.Id);
    }

    public Task<bool> UpdateOrderItemAsync(int orderId, OrderItemUpdateDto updateDto) =>
        RunInStrategyAsync(() => UpdateOrderItemCoreAsync(orderId, updateDto));

    private async Task<bool> UpdateOrderItemCoreAsync(int orderId, OrderItemUpdateDto updateDto)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        // This update locks the order until the commit, so a second call waits
        var locked = await _context.Orders
            .Where(o => o.Id == orderId && o.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.ModifiedDate, DateTime.UtcNow));

        if (locked == 0)
            return false;

        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstAsync(o => o.Id == orderId);

        var item = order.OrderItems.FirstOrDefault(i => i.Id == updateDto.ItemId);
        if (item == null || updateDto.NewQuantity < 1)
            return false;

        var product = await _context.Products.FindAsync(item.ProductId);

        int quantityDifference = updateDto.NewQuantity - item.Quantity;

        if (product == null || product.StockQuantity < quantityDifference)
            return false;

        product.StockQuantity -= quantityDifference;
        item.Quantity = updateDto.NewQuantity;
        order.TotalAmount = order.OrderItems.Sum(i => i.Quantity * i.UnitPrice);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public Task<bool> CancelOrderAsync(int orderId) =>
        RunInStrategyAsync(() => CancelOrderCoreAsync(orderId));

    private async Task<bool> CancelOrderCoreAsync(int orderId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        // Only one call can change the status, so the stock is restored once
        var cancelled = await _context.Orders
            .Where(o => o.Id == orderId && o.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Cancelled));

        if (cancelled == 0)
            return false;

        var items = await _context.OrderItems
            .Where(i => i.OrderId == orderId)
            .ToListAsync();

        foreach (var item in items)
        {
            var product = await _context.Products.FindAsync(item.ProductId);
            if (product != null)
            {
                product.StockQuantity += item.Quantity;
            }
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return true;
    }
}

public class OrderResult
{
    public bool IsSuccess { get; private set; }
    public int OrderId { get; private set; }
    public string ErrorMessage { get; private set; } = string.Empty;

    public static OrderResult Success(int orderId) =>
        new() { IsSuccess = true, OrderId = orderId };

    public static OrderResult Failure(string message) =>
        new() { IsSuccess = false, ErrorMessage = message };
}
