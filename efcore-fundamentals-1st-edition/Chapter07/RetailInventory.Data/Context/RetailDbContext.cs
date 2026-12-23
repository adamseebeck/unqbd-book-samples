// Data/Context/RetailDbContext.cs
using Microsoft.EntityFrameworkCore;
using RetailInventory.Domain.Entities;

namespace RetailInventory.Data.Context
{
    public class RetailDbContext : DbContext
    {
        public RetailDbContext(DbContextOptions<RetailDbContext> options)
            : base(options) { }

        public DbSet<Product> Products => Set<Product>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(RetailDbContext).Assembly);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Seed initial inventory for development
            modelBuilder.Entity<Product>().HasData(
                new Product
                {
                    Id = 1,
                    Name = "Wireless Keyboard",
                    Description = "Bluetooth mechanical keyboard",
                    Price = 79.99m,
                    StockQuantity = 50,
                    CategoryId = 1
                },
                new Product
                {
                    Id = 2,
                    Name = "Ergonomic Office Chair",
                    Description = "Adjustable lumbar support",
                    Price = 299.99m,
                    StockQuantity = 20,
                    CategoryId = 3
                }
            );
        }
    }
}
