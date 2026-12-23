using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailInventory.Domain.Entities;

namespace RetailInventory.Data.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(e => e.Description)
                .HasMaxLength(2000);

            builder.Property(e => e.Price)
                .HasPrecision(18, 2);

            builder.Property(e => e.StockQuantity)
                .HasDefaultValue(0);

            builder.HasIndex(e => e.Name)
                .HasDatabaseName("IX_Products_Name");

            builder.HasIndex(e => new { e.CategoryId, e.Name })
                .HasDatabaseName("IX_Products_CategoryId_Name");

            builder.Property(e => e.IsActive)
                .HasDefaultValue(true);
        }
    }

    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(e => e.Name)
                .IsUnique();

            builder.HasData(
                new Category { Id = 1, Name = "Electronics" },
                new Category { Id = 2, Name = "Office Supplies" },
                new Category { Id = 3, Name = "Furniture" }
            );
        }
    }

    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("Customers");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(e => e.LastName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(255);

            builder.HasIndex(e => e.Email)
                .IsUnique()
                .HasDatabaseName("IX_Customers_Email");

            builder.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(50);

            builder.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()"); // SQL Server; other databases differ
        }
    }

    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("Orders");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.OrderDate)
                .HasDefaultValueSql("GETUTCDATE()"); // SQL Server; other databases differ

            builder.Property(e => e.TotalAmount)
                .HasPrecision(18, 2);
        }
    }

    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.ToTable("OrderItems");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.UnitPrice)
                .HasPrecision(18, 2);

            builder.Property(e => e.Quantity)
                .HasDefaultValue(1);
        }
    }
}
