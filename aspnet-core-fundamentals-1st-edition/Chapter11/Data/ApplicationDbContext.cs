using Microsoft.EntityFrameworkCore;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>().HasMany(o => o.Items).WithOne().IsRequired();
        modelBuilder.Entity<OrderItem>().Property(i => i.UnitPrice).HasPrecision(18, 2);
        modelBuilder.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);

        // One sample product, so you can place an order
        modelBuilder.Entity<Product>().HasData(new Product
        {
            Id = Guid.Parse("7f1c2d3e-4a5b-4c6d-8e9f-0a1b2c3d4e5f"),
            Name = "Keyboard",
            Price = 49.50m
        });
    }
}
