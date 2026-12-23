public static class DbInitializer
{
    public static async Task SeedAsync(WarehouseDbContext context)
    {
        await context.Database.MigrateAsync();

        if (await context.Warehouses.AnyAsync())
        {
            return;
        }

        var warehouse = new Warehouse
        {
            Code = "MAIN",
            Name = "Main Distribution Center",
            Location = "Chicago, IL",
            Status = OperationalStatus.Active,
            IsActive = true
        };

        context.Warehouses.Add(warehouse);

        var products = new[]
        {
            new Product { Sku = "ELE0001", Name = "Wireless Mouse", UnitPrice = 29.99m, IsActive = true },
            new Product { Sku = "ELE0002", Name = "Mechanical Keyboard", UnitPrice = 89.99m, IsActive = true },
            new Product { Sku = "OFF0001", Name = "Ergonomic Chair", UnitPrice = 299.99m, IsActive = true }
        };

        context.Products.AddRange(products);

        await context.SaveChangesAsync();

        foreach (var product in products)
        {
            context.StockItems.Add(new StockItem
            {
                Id = Guid.NewGuid(),
                ProductSku = product.Sku,
                WarehouseCode = warehouse.Code,
                OnHand = 100,
                Reserved = 0,
                ReorderThreshold = 20,
                RowVersion = Array.Empty<byte>()
            });
        }

        await context.SaveChangesAsync();
    }
}
