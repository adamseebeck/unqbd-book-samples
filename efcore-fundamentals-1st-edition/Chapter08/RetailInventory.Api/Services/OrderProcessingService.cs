using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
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

    public Task<OrderResult> ProcessNewOrderAsync(CreateOrderRequest request) =>
        RunInStrategyAsync(() => ProcessNewOrderCoreAsync(request));

    private async Task<OrderResult> ProcessNewOrderCoreAsync(CreateOrderRequest request)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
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
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();

            _logger.LogError(ex, "Database error processing order for customer {CustomerId}",
                request.CustomerId);

            return OrderResult.Failure("A database error occurred while processing your order");
        }
    }

    public async Task<bool> UpdateOrderItemAsync(int orderId, OrderItemUpdateDto updateDto)
    {
        // Using implicit transaction for single SaveChanges; explicit transaction
        // not required here as this is an atomic update of one entity group
        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null || order.Status != OrderStatus.Pending)
            return false;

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
        return true;
    }

    public Task<bool> CancelOrderAsync(int orderId) =>
        RunInStrategyAsync(() => CancelOrderCoreAsync(orderId));

    private async Task<bool> CancelOrderCoreAsync(int orderId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            // Idempotency check: prevent double inventory restoration
            if (order == null || order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Cancelled)
                return false;

            foreach (var item in order.OrderItems)
            {
                var product = await _context.Products.FindAsync(item.ProductId);
                if (product != null)
                {
                    product.StockQuantity += item.Quantity;
                }
            }

            order.Status = OrderStatus.Cancelled;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public Task<Order> ProcessOrderAsync(int customerId, List<OrderItemDto> items) =>
        RunInStrategyAsync(() => ProcessOrderCoreAsync(customerId, items));

    private async Task<Order> ProcessOrderCoreAsync(int customerId, List<OrderItemDto> items)
    {
        int retryCount = 0;
        const int maxRetries = 3;

        while (retryCount < maxRetries)
        {
            // Every attempt gets its own transaction
            using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.ReadCommitted);

            try
            {
                var order = new Order
                {
                    CustomerId = customerId,
                    OrderDate = DateTime.UtcNow,
                    Status = OrderStatus.Pending
                };

                foreach (var item in items)
                {
                    var product = await _context.Products
                        .FirstAsync(p => p.Id == item.ProductId);

                    if (item.Quantity < 1 || product.StockQuantity < item.Quantity)
                    {
                        throw new InvalidOperationException(
                            $"Invalid quantity or insufficient stock for product {product.Name}");
                    }

                    product.StockQuantity -= item.Quantity;

                    order.OrderItems.Add(new OrderItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price
                    });
                }

                order.TotalAmount = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return order;
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                retryCount++;

                if (retryCount >= maxRetries) throw;

                // Clear tracked entities and wait before retry
                _context.ChangeTracker.Clear();
                await Task.Delay(100 * retryCount);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        throw new InvalidOperationException("Max retries exceeded");
    }

    public async Task<Order> ProcessOrderWithRetryAsync(
        int customerId,
        List<OrderItemDto> items)
    {
        int maxRetries = 3;
        int delayMs = 100;

        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                return await ProcessOrderAsync(customerId, items);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (attempt == maxRetries - 1) throw;

                await Task.Delay(delayMs * (int)Math.Pow(2, attempt));
            }
        }

        throw new InvalidOperationException("Max retries exceeded");
    }

    public Task<OrderResult> CreateOrderAsync(
        int customerId,
        IReadOnlyList<OrderItemDto> items,
        CancellationToken cancellationToken = default) =>
        RunInStrategyAsync(() => CreateOrderCoreAsync(customerId, items, cancellationToken));

    private async Task<OrderResult> CreateOrderCoreAsync(
        int customerId,
        IReadOnlyList<OrderItemDto> items,
        CancellationToken cancellationToken)
    {
        if (!items.Any() || items.Any(i => i.Quantity < 1))
        {
            return OrderResult.Failure(
                "Order must contain at least one item, each with a quantity of 1 or more");
        }

        const int maxRetries = 3;
        int attempt = 0;

        while (true)
        {
            using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Snapshot, cancellationToken);

            try
            {
                var order = await BuildOrderAsync(customerId, items, cancellationToken);

                _context.Orders.Add(order);
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogInformation(
                    "Order {OrderId} created successfully for customer {CustomerId}",
                    order.Id, customerId);

                return OrderResult.Success(order.Id);
            }
            catch (InvalidOperationException ex) when
                (ex.Message.Contains("not found") || ex.Message.Contains("Insufficient stock"))
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning("Order validation failed: {Message}", ex.Message);
                return OrderResult.Failure(ex.Message);
            }
            // Under Snapshot isolation SQL Server reports the conflict as error 3960
            catch (Exception ex) when (ex is DbUpdateConcurrencyException ||
                ex.GetBaseException() is SqlException { Number: 3960 })
            {
                await transaction.RollbackAsync(cancellationToken);
                attempt++;

                if (attempt >= maxRetries)
                {
                    _logger.LogError(ex,
                        "Concurrency conflict unresolved after {MaxRetries} attempts",
                        maxRetries);
                    return OrderResult.Failure(
                        "The stock changed while your order was processed. Please try again.");
                }

                _logger.LogWarning(
                    "Concurrency conflict detected on attempt {Attempt}. Retrying...",
                    attempt);

                await Task.Delay(100 * attempt, cancellationToken);

                // Clear tracked entities to ensure fresh data on retry
                _context.ChangeTracker.Clear();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }

    private async Task<Order> BuildOrderAsync(
        int customerId,
        IReadOnlyList<OrderItemDto> items,
        CancellationToken cancellationToken)
    {
        var order = new Order
        {
            CustomerId = customerId,
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending
        };

        foreach (var dto in items)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == dto.ProductId, cancellationToken);

            if (product == null)
            {
                throw new InvalidOperationException($"Product {dto.ProductId} not found");
            }

            if (product.StockQuantity < dto.Quantity)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock for {product.Name}. Available: {product.StockQuantity}");
            }

            product.StockQuantity -= dto.Quantity;

            order.OrderItems.Add(new OrderItem
            {
                ProductId = dto.ProductId,
                Quantity = dto.Quantity,
                UnitPrice = product.Price
            });
        }

        order.TotalAmount = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);

        return order;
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
