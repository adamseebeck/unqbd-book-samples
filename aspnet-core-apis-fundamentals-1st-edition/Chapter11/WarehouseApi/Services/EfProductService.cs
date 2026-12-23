using Microsoft.Data.SqlClient;

public class EfProductService : IProductService
{
    private readonly WarehouseDbContext _context;

    public EfProductService(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Sku == sku, cancellationToken);
    }

    public async Task<PagedResult<Product>> SearchAsync(string? nameFilter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(nameFilter))
        {
            query = query.Where(p => p.Name.Contains(nameFilter));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Sku)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>(items, totalCount, page, pageSize);
    }

    public async Task<Product> CreateAsync(Product product, CancellationToken cancellationToken = default)
    {
        if (await _context.Products.AnyAsync(p => p.Sku == product.Sku, cancellationToken))
        {
            throw new InvalidOperationException($"Product {product.Sku} already exists");
        }

        _context.Products.Add(product);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        // Error 2627 is a duplicate key: another request just created this product
        catch (DbUpdateException ex) when (ex.InnerException
            is SqlException { Number: 2627 })
        {
            throw new InvalidOperationException($"Product {product.Sku} already exists");
        }

        return product;
    }

    public async Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Products.FindAsync(new object[] { product.Sku }, cancellationToken)
            ?? throw new InvalidOperationException("Product not found");

        existing.Name = product.Name;
        existing.Description = product.Description;
        existing.UnitPrice = product.UnitPrice;
        existing.IsActive = product.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
    }
}
