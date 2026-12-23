using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using RetailSystem.Domain;

namespace RetailSystem.Data;

public class RetailSystemDbContext : DbContext
{
    public RetailSystemDbContext(DbContextOptions<RetailSystemDbContext> options)
        : base(options)
    {
        // Keep the loaded children of a soft-deleted entity
        ChangeTracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
    }

    public DbSet<Product> Products { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }
    public DbSet<PaymentMethod> PaymentMethods { get; set; }
    public DbSet<SupplierPerformanceReport> SupplierPerformanceReports { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigurePaymentHierarchy(modelBuilder);
        ConfigureOwnedEntities(modelBuilder);
        ConfigureValueConverters(modelBuilder);
        ConfigureShadowProperties(modelBuilder);
        ConfigureGlobalFilters(modelBuilder);
        ConfigureKeylessEntities(modelBuilder);
    }

    private void ConfigurePaymentHierarchy(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentMethod>()
            .Property<string>("PaymentType")
            .HasMaxLength(20);

        modelBuilder.Entity<PaymentMethod>()
            .HasDiscriminator<string>("PaymentType")
            .HasValue<CreditCardPayment>("CreditCard")
            .HasValue<BankTransferPayment>("BankTransfer")
            .HasValue<CashPayment>("Cash");

        modelBuilder.Entity<PaymentMethod>()
            .Property(p => p.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CreditCardPayment>()
            .Property(c => c.CardLastFour)
            .HasMaxLength(4);

        modelBuilder.Entity<BankTransferPayment>()
            .Property(b => b.AccountLastFour)
            .HasMaxLength(4);

        modelBuilder.Entity<BankTransferPayment>()
            .Property(b => b.SwiftCode)
            .HasMaxLength(11);
    }

    private void ConfigureOwnedEntities(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>()
            .OwnsOne(c => c.ShippingAddress, address =>
            {
                address.Property(a => a.Street)
                    .HasColumnName("ShippingStreet")
                    .HasMaxLength(200);
                address.Property(a => a.City)
                    .HasColumnName("ShippingCity")
                    .HasMaxLength(100);
                address.Property(a => a.PostalCode)
                    .HasColumnName("ShippingPostalCode")
                    .HasMaxLength(20);
                address.Property(a => a.Country)
                    .HasColumnName("ShippingCountry")
                    .HasMaxLength(100);
            });

        modelBuilder.Entity<Customer>()
            .OwnsOne(c => c.BillingAddress, address =>
            {
                address.Property(a => a.Street)
                    .HasColumnName("BillingStreet")
                    .HasMaxLength(200);
                address.Property(a => a.City)
                    .HasColumnName("BillingCity")
                    .HasMaxLength(100);
                address.Property(a => a.PostalCode)
                    .HasColumnName("BillingPostalCode")
                    .HasMaxLength(20);
                address.Property(a => a.Country)
                    .HasColumnName("BillingCountry")
                    .HasMaxLength(100);
            });
    }

    private void ConfigureValueConverters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>()
            .Property(p => p.UnitPrice)
            .HasConversion<MoneyConverter>()
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(o => o.TotalAmount)
            .HasConversion<MoneyConverter>()
            .HasPrecision(18, 2);

        modelBuilder.Entity<OrderItem>()
            .Property(i => i.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(50);
    }

    private void ConfigureShadowProperties(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
            .Where(e => typeof(BaseEntity).IsAssignableFrom(e.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType)
                .Property<DateTime>("CreatedDate");

            modelBuilder.Entity(entityType.ClrType)
                .Property<DateTime>("ModifiedDate");
        }
    }

    private void ConfigureGlobalFilters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>()
            .Property<bool>("IsDeleted");

        modelBuilder.Entity<Product>()
            .HasQueryFilter(p => !EF.Property<bool>(p, "IsDeleted"));

        modelBuilder.Entity<Order>()
            .Property<bool>("IsDeleted");

        modelBuilder.Entity<Order>()
            .HasQueryFilter(o => !EF.Property<bool>(o, "IsDeleted"));
    }

    private void ConfigureKeylessEntities(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SupplierPerformanceReport>()
            .HasNoKey()
            .ToView(null);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        HandleSoftDeletes();
        UpdateAuditMetadata();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        HandleSoftDeletes();
        UpdateAuditMetadata();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void UpdateAuditMetadata()
    {
        // An owned entity, such as an address, has its own entry, so check it too
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added
                     || e.State == EntityState.Modified
                     || e.References.Any(r => r.TargetEntry != null
                         && r.TargetEntry.Metadata.IsOwned()
                         && r.TargetEntry.State != EntityState.Unchanged));

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added
                && entry.Metadata.FindProperty("CreatedDate") != null)
            {
                entry.Property("CreatedDate").CurrentValue = DateTime.UtcNow;
            }

            if (entry.Metadata.FindProperty("ModifiedDate") != null)
            {
                entry.Property("ModifiedDate").CurrentValue = DateTime.UtcNow;
            }
        }
    }

    private void HandleSoftDeletes()
    {
        var deletedEntries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Deleted);

        foreach (var entry in deletedEntries)
        {
            if (entry.Metadata.FindProperty("IsDeleted") != null)
            {
                // Unchanged first, so that only the flag is written
                entry.State = EntityState.Unchanged;
                entry.Property("IsDeleted").CurrentValue = true;
            }
        }
    }
}
