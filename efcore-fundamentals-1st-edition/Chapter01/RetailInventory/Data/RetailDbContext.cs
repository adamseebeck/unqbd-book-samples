using Microsoft.EntityFrameworkCore;
using RetailInventory.Domain.Entities;

namespace RetailInventory.Data;

/// <summary>
/// Coordinates database operations for the Inventory and Order
/// Management System. This context manages products, inventory levels,
/// customer data, and order processing.
/// </summary>
public class RetailDbContext : DbContext
{
    public RetailDbContext(DbContextOptions<RetailDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Product catalog including SKUs, pricing, and stock levels.
    /// </summary>
    public DbSet<Product> Products { get; set; }

    /// <summary>
    /// Product categorization for catalog organization.
    /// </summary>
    public DbSet<Category> Categories { get; set; }

    /// <summary>
    /// Customer accounts and contact information.
    /// </summary>
    public DbSet<Customer> Customers { get; set; }

    /// <summary>
    /// Customer orders with status and totals.
    /// </summary>
    public DbSet<Order> Orders { get; set; }

    /// <summary>
    /// Individual line items within orders.
    /// </summary>
    public DbSet<OrderItem> OrderItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Fluent API configurations will be applied here
        // to define relationships, indexes, and constraints
        base.OnModelCreating(modelBuilder);
    }
}
