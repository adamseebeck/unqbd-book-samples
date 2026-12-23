using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Data.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
            builder.Property(p => p.Sku).HasMaxLength(50);
            builder.Property(p => p.Description).HasMaxLength(2000);
            builder.Property(p => p.Price).HasPrecision(18, 2);
            builder.Property(p => p.RowVersion).IsRowVersion();
            builder.HasMany(p => p.ProductCategories)
                .WithOne(pc => pc.Product)
                .HasForeignKey(pc => pc.ProductId);

            // Sample products
            builder.HasData(
                new Product { Id = 1, Name = "Wireless Mouse", Sku = "ELEC-001", Price = 24.99m, StockQuantity = 50, ReorderPoint = 10, CategoryId = 1, SupplierId = 1 },
                new Product { Id = 2, Name = "Mechanical Keyboard", Sku = "ELEC-002", Price = 79.99m, StockQuantity = 8, ReorderPoint = 10, CategoryId = 1, SupplierId = 1 },
                new Product { Id = 3, Name = "Desk Organizer", Sku = "OFFC-001", Price = 14.50m, StockQuantity = 30, ReorderPoint = 5, CategoryId = 2, SupplierId = 1 });
        }
    }

    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
            builder.HasIndex(c => c.Name).IsUnique();
            builder.HasMany(c => c.ProductCategories)
                .WithOne(pc => pc.Category)
                .HasForeignKey(pc => pc.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Sample categories
            builder.HasData(
                new Category { Id = 1, Name = "Electronics" },
                new Category { Id = 2, Name = "Office Supplies" });
        }
    }

    public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
    {
        public void Configure(EntityTypeBuilder<Supplier> builder)
        {
            builder.Property(s => s.Name).IsRequired().HasMaxLength(200);
            builder.Property(s => s.ContactEmail).HasMaxLength(255);
            builder.Property(s => s.Priority).HasConversion<string>().HasMaxLength(50);
            builder.HasMany(s => s.Products)
                .WithOne(p => p.Supplier)
                .HasForeignKey(p => p.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            // Sample supplier
            builder.HasData(new Supplier { Id = 1, Name = "Lakeside Supply", ContactEmail = "orders@example.com" });
            builder.OwnsOne(s => s.Address).HasData(
                new { SupplierId = 1, Street = "100 Main Street", City = "Springfield", PostalCode = "00000", Country = "USA" });
        }
    }

    public class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
    {
        public void Configure(EntityTypeBuilder<ProductCategory> builder)
        {
            builder.HasKey(pc => new { pc.ProductId, pc.CategoryId });
            builder.Property(pc => pc.AddedDate).HasDefaultValueSql("GETUTCDATE()");
        }
    }

    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.Property(c => c.Name).IsRequired().HasMaxLength(200);
            builder.Property(c => c.Email).IsRequired().HasMaxLength(255);
            builder.HasIndex(c => c.Email).IsUnique();
            builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(50);
            builder.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            builder.Property(c => c.RowVersion).IsRowVersion();
            builder.HasOne(c => c.Profile)
                .WithOne(cp => cp.Customer)
                .HasForeignKey<CustomerProfile>(cp => cp.CustomerId);

            // Sample customer
            builder.HasData(new Customer
            {
                Id = 1,
                Name = "Sample Customer",
                Email = "customer@example.com",
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
        }
    }

    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.Property(o => o.TotalAmount).HasPrecision(18, 2);
            builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(50);
            builder.Property(o => o.RowVersion).IsRowVersion();
        }
    }

    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.Property(oi => oi.UnitPrice).HasPrecision(18, 2);
            builder.HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
