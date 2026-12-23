using Microsoft.EntityFrameworkCore;

public class WarehouseDbContext : DbContext
{
    public WarehouseDbContext(DbContextOptions<WarehouseDbContext> options)
        : base(options) { }

    public DbSet<StockItem> StockItems { get; set; } = null!;
    public DbSet<Product> Products { get; set; } = null!;
}
