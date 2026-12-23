using Microsoft.EntityFrameworkCore;
using RetailInventory.Data.Context;
using RetailInventory.Domain.Entities;

namespace RetailInventory.Api.Services;

public class ProductCatalogService
{
    private readonly RetailDbContext _context;

    public ProductCatalogService(RetailDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<ProductSummaryDto>> SearchProductsAsync(
        ProductSearchCriteria criteria)
    {
        // Keep the page values in a range that cannot overflow in Skip
        criteria.PageNumber = Math.Clamp(criteria.PageNumber, 1, 1_000_000);
        criteria.PageSize = Math.Clamp(criteria.PageSize, 1, 50);

        // Start with IQueryable for composability
        IQueryable<Product> query = _context.Products
            .AsNoTracking()
            .Where(p => p.IsActive);

        // Apply filters conditionally
        if (!string.IsNullOrWhiteSpace(criteria.CategoryName))
        {
            query = query.Where(p => p.Category.Name == criteria.CategoryName);
        }

        if (criteria.MinPrice.HasValue)
        {
            query = query.Where(p => p.Price >= criteria.MinPrice.Value);
        }

        if (criteria.MaxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= criteria.MaxPrice.Value);
        }

        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            query = query.Where(p => p.Name.Contains(criteria.SearchTerm) ||
                                     p.Description!.Contains(criteria.SearchTerm));
        }

        // Get total count for pagination metadata
        int totalCount = await query.CountAsync();

        // Apply sorting
        query = ApplySorting(query, criteria.SortBy, criteria.SortOrder?.ToLower() == "desc")
            .ThenBy(p => p.Id);

        // Project to DTO before pagination to reduce data transfer
        IQueryable<ProductSummaryDto> projectedQuery = query
            .Select(p => new ProductSummaryDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                StockQuantity = p.StockQuantity,
                CategoryName = p.Category.Name,
                Sku = p.Sku
            });

        // Apply pagination
        List<ProductSummaryDto> items = await projectedQuery
            .Skip((criteria.PageNumber - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync();

        return new PagedResult<ProductSummaryDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = criteria.PageNumber,
            PageSize = criteria.PageSize
        };
    }

    public async Task<OrderDetailsDto> GetOrderDetailsAsync(int orderId)
    {
        // Include statements are optional when projecting with Select but shown here for clarity
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                    .ThenInclude(p => p.Category)
            .Where(o => o.Id == orderId)
            .Select(o => new OrderDetailsDto
            {
                OrderId = o.Id,
                OrderDate = o.OrderDate,
                CustomerName = o.Customer.FirstName + " " + o.Customer.LastName,
                TotalAmount = o.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice),
                Items = o.OrderItems.Select(oi => new OrderItemDetailsDto
                {
                    ProductName = oi.Product.Name,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    Category = oi.Product.Category.Name
                }).ToList()
            })
            .FirstOrDefaultAsync();

        return order ?? throw new KeyNotFoundException($"Order {orderId} not found");
    }

    private static IOrderedQueryable<Product> ApplySorting(
        IQueryable<Product> query,
        string sortBy,
        bool descending)
    {
        return (sortBy?.ToLower(), descending) switch
        {
            ("price", true) => query.OrderByDescending(p => p.Price),
            ("price", false) => query.OrderBy(p => p.Price),
            ("stock", true) => query.OrderByDescending(p => p.StockQuantity),
            ("stock", false) => query.OrderBy(p => p.StockQuantity),
            (_, true) => query.OrderByDescending(p => p.Name),
            (_, false) => query.OrderBy(p => p.Name)
        };
    }
}

public class ProductSearchCriteria
{
    public string? CategoryName { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? SearchTerm { get; set; }
    public string SortBy { get; set; } = "name";
    public string SortOrder { get; set; } = "asc";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class OrderDetailsDto
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public List<OrderItemDetailsDto> Items { get; set; } = new();
}

public class OrderItemDetailsDto
{
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string Category { get; set; } = string.Empty;
}

public class ProductSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}
