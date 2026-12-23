using Microsoft.EntityFrameworkCore;

public class ProductService : IProductService
{
    private readonly WarehouseDbContext _db;

    public ProductService(WarehouseDbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<ProductDto>> SearchAsync(
        string? searchTerm, CancellationToken ct) =>
        await _db.Products
            .Where(p => p.IsActive && (searchTerm == null || p.Name.Contains(searchTerm)))
            .OrderBy(p => p.Sku)
            .Select(p => new ProductDto(p.Id, p.Sku, p.Name, p.UnitPrice))
            .ToListAsync(ct);
}
