using InventoryManagement.Data;
using Microsoft.EntityFrameworkCore;

// SQLite has no rowversion type and no GETUTCDATE(), so swap those defaults for tests
public class SqliteInventoryDbContext : InventoryDbContext
{
    public SqliteInventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            if (property.IsConcurrencyToken && property.ClrType == typeof(byte[]))
            {
                property.SetDefaultValueSql("randomblob(8)");
            }
            else if (property.GetDefaultValueSql() == "GETUTCDATE()")
            {
                property.SetDefaultValueSql("CURRENT_TIMESTAMP");
            }
        }
    }
}
