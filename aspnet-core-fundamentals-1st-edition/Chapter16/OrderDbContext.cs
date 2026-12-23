using Microsoft.EntityFrameworkCore;

public class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}

public class Order
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = "";
    public string Region { get; set; } = "";
}
