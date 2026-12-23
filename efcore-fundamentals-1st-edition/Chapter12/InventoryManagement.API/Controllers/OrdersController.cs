using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ardalis.Specification.EntityFrameworkCore;
using InventoryManagement.Data;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Specifications;
using InventoryManagement.API.Models;

namespace InventoryManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly InventoryDbContext _context;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            InventoryDbContext context,
            ILogger<OrdersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<PaginatedList<OrderSummaryDto>>> GetOrders(
            [FromQuery] OrderSearchRequest request)
        {
            request.PageNumber = Math.Clamp(request.PageNumber, 1, 1_000_000);
            request.PageSize = Math.Clamp(request.PageSize, 1, 50);

            var spec = new OrderSearchSpecification(
                request.CustomerId,
                request.Status,
                request.StartDate,
                request.EndDate);

            var query = _context.Orders
                .WithSpecification(spec)
                .AsNoTracking();

            var totalCount = await query.CountAsync();

            var orders = await query
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(o => new OrderSummaryDto
                {
                    Id = o.Id,
                    CustomerName = o.Customer.Name,
                    OrderDate = o.OrderDate,
                    Status = o.Status.ToString(),
                    ItemCount = o.OrderItems.Count,
                    TotalAmount = o.TotalAmount
                })
                .ToListAsync();

            return new PaginatedList<OrderSummaryDto>(
                orders,
                totalCount,
                request.PageNumber,
                request.PageSize);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<OrderDetailDto>> GetOrder(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .ThenInclude(i => i.Product)
                .Where(o => o.Id == id)
                .Select(o => new OrderDetailDto
                {
                    Id = o.Id,
                    CustomerName = o.Customer.Name,
                    CustomerEmail = o.Customer.Email,
                    OrderDate = o.OrderDate,
                    Status = o.Status.ToString(),
                    TotalAmount = o.TotalAmount,
                    RowVersion = o.RowVersion,
                    Items = o.OrderItems.Select(i => new OrderItemDto
                    {
                        ProductName = i.Product.Name,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        LineTotal = i.Quantity * i.UnitPrice
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (order == null)
            {
                return NotFound();
            }

            return order;
        }

        [HttpPost]
        public async Task<ActionResult<OrderResponse>> CreateOrder(
            CreateOrderRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // EnableRetryOnFailure requires explicit transactions to run inside the execution strategy
            var strategy = _context.Database.CreateExecutionStrategy();

            try
            {
                return await strategy.ExecuteAsync<ActionResult<OrderResponse>>(async () =>
                {
                    // Start each attempt with fresh data
                    _context.ChangeTracker.Clear();

                    // Leaving this block without a commit rolls the transaction back
                    using var transaction = await _context.Database.BeginTransactionAsync();

                    var customer = await _context.Customers
                        .FindAsync(request.CustomerId);

                    if (customer == null)
                    {
                        return BadRequest(new { error = "Customer not found" });
                    }

                    // Batch load products to prevent N+1 queries
                    var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
                    var products = await _context.Products
                        .Where(p => productIds.Contains(p.Id))
                        .ToDictionaryAsync(p => p.Id);

                    var order = new Order
                    {
                        CustomerId = request.CustomerId,
                        OrderDate = DateTime.UtcNow,
                        Status = OrderStatus.Pending,
                        OrderItems = new List<OrderItem>()
                    };

                    foreach (var item in request.Items)
                    {
                        if (!products.TryGetValue(item.ProductId, out var product))
                        {
                            return BadRequest(new { error = $"Product {item.ProductId} not found" });
                        }

                        if (product.StockQuantity < item.Quantity)
                        {
                            return BadRequest(new {
                                error = $"Insufficient stock for {product.Name}"
                            });
                        }

                        order.OrderItems.Add(new OrderItem
                        {
                            ProductId = item.ProductId,
                            Quantity = item.Quantity,
                            UnitPrice = product.Price
                        });

                        product.StockQuantity -= item.Quantity;
                    }

                    order.CalculateTotal();
                    _context.Orders.Add(order);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    var response = new OrderResponse
                    {
                        Id = order.Id,
                        OrderDate = order.OrderDate,
                        Status = order.Status.ToString(),
                        TotalAmount = order.TotalAmount
                    };

                    return CreatedAtAction(
                        nameof(GetOrder),
                        new { id = order.Id },
                        response);
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new {
                    error = "Stock changed while the order was being placed. Please try again."
                });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to create order");

                return StatusCode(500, new {
                    error = "An error occurred while processing the order"
                });
            }
        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateOrderStatus(
            int id,
            UpdateStatusRequest request)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
            {
                return NotFound();
            }

            if (!Enum.TryParse<OrderStatus>(request.Status, out var newStatus) ||
                !Enum.IsDefined(newStatus))
            {
                return BadRequest(new { error = "Invalid status value" });
            }

            // Cancelling restores stock, so only CancelOrder may do it, and only once
            if (order.Status == OrderStatus.Cancelled ||
                newStatus == OrderStatus.Cancelled)
            {
                return BadRequest(new {
                    error = "Use DELETE to cancel; a cancelled order cannot change"
                });
            }

            // A status can only move forward
            if (newStatus < order.Status)
            {
                return BadRequest(new {
                    error = "An order cannot go back to an earlier status"
                });
            }

            order.Status = newStatus;
            _context.Entry(order).Property(o => o.RowVersion).OriginalValue = request.RowVersion;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new {
                    error = "Order was modified by another process"
                });
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            try
            {
                return await strategy.ExecuteAsync<IActionResult>(async () =>
                {
                    _context.ChangeTracker.Clear();

                    using var transaction = await _context.Database.BeginTransactionAsync();

                    var order = await _context.Orders
                        .Include(o => o.OrderItems)
                        .FirstOrDefaultAsync(o => o.Id == id);

                    if (order == null)
                    {
                        return NotFound();
                    }

                    if (order.Status == OrderStatus.Cancelled)
                    {
                        return NoContent(); // Already cancelled; don't restore stock twice
                    }

                    if (order.Status == OrderStatus.Shipped ||
                        order.Status == OrderStatus.Delivered)
                    {
                        return BadRequest(new {
                            error = "Cannot cancel shipped or delivered orders"
                        });
                    }

                    // Restore inventory - batch load to prevent N+1
                    var productIds = order.OrderItems.Select(i => i.ProductId).Distinct().ToList();
                    var products = await _context.Products
                        .Where(p => productIds.Contains(p.Id))
                        .ToDictionaryAsync(p => p.Id);

                    foreach (var item in order.OrderItems)
                    {
                        if (products.TryGetValue(item.ProductId, out var product))
                        {
                            product.StockQuantity += item.Quantity;
                        }
                    }

                    order.Status = OrderStatus.Cancelled;
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return NoContent();
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new {
                    error = "Order was modified by another user"
                });
            }
        }
    }
}
