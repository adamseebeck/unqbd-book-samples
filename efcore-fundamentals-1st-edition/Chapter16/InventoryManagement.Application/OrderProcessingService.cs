using InventoryManagement.Data;
using InventoryManagement.Data.Repositories;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Specifications;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application;

public class OrderItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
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

public class OrderProcessingService
{
    private readonly InventoryDbContext _context;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRepository<Product> _productRepository;

    public OrderProcessingService(
        InventoryDbContext context,
        IUnitOfWork unitOfWork,
        IRepository<Product> productRepository)
    {
        _context = context;
        _unitOfWork = unitOfWork;
        _productRepository = productRepository;
    }

    // Direct DbContext usage for simple queries (legacy approach being phased out)
    public async Task<Customer?> GetCustomerAsync(int customerId)
    {
        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId);
    }

    // Specification pattern for complex inventory queries
    public async Task<IReadOnlyList<Product>> GetLowStockProductsAsync(int threshold)
    {
        var spec = new LowStockSpecification(threshold);
        return await _productRepository.ListAsync(spec);
    }

    // Unit of Work for transactional consistency across aggregates (preferred approach)
    public async Task<OrderResult> ProcessOrderAsync(int customerId, List<OrderItemRequest> items)
    {
        // EnableRetryOnFailure requires explicit transactions to run inside the execution strategy
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            // Start each attempt with fresh data
            _context.ChangeTracker.Clear();

            // If anything throws before the commit, disposing the transaction rolls it back
            using var transaction = await _unitOfWork.BeginTransactionAsync();

            var order = new Order
            {
                CustomerId = customerId,
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending
            };

            foreach (var item in items)
            {
                var product = await _productRepository.GetByIdAsync(item.ProductId);

                if (product == null || item.Quantity < 1 ||
                    product.StockQuantity < item.Quantity)
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear(); // Forget the stock changes made so far
                    return OrderResult.Failure($"Insufficient stock for product {item.ProductId}");
                }

                product.StockQuantity -= item.Quantity;

                order.OrderItems.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price
                });

                await _productRepository.Update(product);
            }

            order.CalculateTotal();

            await _unitOfWork.Repository<Order>().AddAsync(order);
            await _unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();

            return OrderResult.Success(order.Id);
        });
    }

    public async Task<Order?> FetchOrderForProcessingAsync(int orderId)
    {
        return await _context.Orders
            .TagWith("Operation: FetchOrderForProcessing")
            .TagWithCallSite()
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);
    }
}
