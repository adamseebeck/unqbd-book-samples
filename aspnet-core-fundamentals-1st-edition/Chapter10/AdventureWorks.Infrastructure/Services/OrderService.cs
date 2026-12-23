using System.Security.Claims;
using AdventureWorks.Core;
using AdventureWorks.Core.Entities;
using AdventureWorks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Infrastructure.Services;

public class OrderService
{
    private readonly ApplicationDbContext _context;

    public OrderService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<Order>> CreateOrderAsync(
        ClaimsPrincipal user,
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            return Result<Order>.Failure("User not authenticated");
        }

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (customer == null)
        {
            return Result<Order>.Failure("Customer profile not found");
        }

        // EnableRetryOnFailure needs the whole transaction inside an execution strategy
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            // Start clean if this is a retry
            _context.ChangeTracker.Clear();

            await using var transaction = await _context.Database
                .BeginTransactionAsync(cancellationToken);

            try
            {
                var order = Order.Create(customer.Id, request.OrderNumber);

                _context.Orders.Add(order);

                foreach (var item in request.Items)
                {
                    var inventory = await _context.InventoryItems
                        .Include(i => i.Product)
                        .FirstOrDefaultAsync(
                            i => i.ProductId == item.ProductId
                                && i.Quantity >= item.Quantity,
                            cancellationToken);

                    if (inventory == null || inventory.Quantity < item.Quantity)
                    {
                        await transaction.RollbackAsync();
                        return Result<Order>.Failure(
                            $"Insufficient inventory for product {item.ProductId}");
                    }

                    inventory.ReserveStock(item.Quantity);

                    // The price comes from the product table, never from the request
                    order.AddItem(item.ProductId, item.Quantity, inventory.Product.Price);
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return Result<Order>.Success(order);
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                return Result<Order>.Failure(
                    "Inventory was modified by another transaction. Please retry.");
            }
        });
    }

    public async Task<OrderDetails?> GetOrderDetailsAsync(
        ClaimsPrincipal user,
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return await _context.Orders
            .AsNoTracking()
            .Where(o => o.Id == orderId && o.Customer.UserId == userId)
            .Select(o => new OrderDetails
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                RowVersion = o.RowVersion,
                Items = o.OrderItems.Select(i => new OrderItemDetails
                {
                    ProductName = i.Product.Name,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderSummary>> GetUserOrdersAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await _context.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.OrderDate)
            .Take(50)
            .Select(o => new OrderSummary
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                TotalAmount = o.OrderItems.Sum(i => i.Quantity * i.UnitPrice)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Result> TransferInventoryAsync(
        Guid sourceId,
        Guid destinationId,
        int quantity)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            // Start clean if this is a retry
            _context.ChangeTracker.Clear();

            await using var transaction = await _context.Database
                .BeginTransactionAsync();

            try
            {
                var source = await _context.InventoryItems
                    .FindAsync(sourceId);
                var destination = await _context.InventoryItems
                    .FindAsync(destinationId);

                if (source is null || destination is null)
                {
                    return Result.Failure("Inventory item not found");
                }

                if (source.ProductId != destination.ProductId)
                {
                    return Result.Failure(
                        "Both items must hold the same product");
                }

                if (quantity < 1 || source.Quantity < quantity)
                {
                    return Result.Failure("Not enough stock");
                }

                source.DecreaseStock(quantity);
                destination.IncreaseStock(quantity);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Result.Success();
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                return Result.Failure(
                    "Inventory was modified by another transaction. Please retry.");
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }

    public async Task<IReadOnlyList<Order>> GetMyOrdersAsync(
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException();
        }

        return await _context.Orders
            .AsNoTracking()
            .Where(o => o.Customer.UserId == userId)
            .OrderByDescending(o => o.OrderDate)
            .Take(50)
            .ToListAsync(cancellationToken);
    }
}
