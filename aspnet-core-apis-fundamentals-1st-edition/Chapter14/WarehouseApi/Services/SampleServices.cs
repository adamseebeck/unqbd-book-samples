namespace WarehouseApi.Services;

public class SampleProductService : IProductService
{
    public Task<ProductDetail?> GetBySkuAsync(string sku) =>
        Task.FromResult(sku == "ELEC-0001"
            ? new ProductDetail
            {
                Sku = sku,
                Name = "Wireless Mouse",
                Description = "Compact wireless mouse",
                UnitPrice = 29.99m,
                IsActive = true,
                Category = "Electronics",
                LastRestockedDate = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)
            }
            : null);
}

public class SampleOrderService : IOrderService
{
    public Task<OrderDetail?> GetByIdAsync(Guid orderId) =>
        Task.FromResult<OrderDetail?>(new OrderDetail
        {
            OrderId = orderId,
            CustomerReference = "WEB-1001",
            Status = "Pending",
            CreatedDate = new DateTime(2026, 1, 20, 9, 30, 0, DateTimeKind.Utc),
            FulfillmentWarehouseCode = "MAIN",
            TotalValue = 59.98m
        });
}

public class SampleInventoryService : IInventoryService
{
    public Task<IEnumerable<InventoryItem>> GetInventoryAsync(string warehouseCode, string? skuFilter)
    {
        IEnumerable<InventoryItem> items =
        [
            new() { Sku = "ELEC-0001", Quantity = 100, ReservedQuantity = 5, LastUpdated = DateTime.UtcNow },
            new() { Sku = "ELEC-0002", Quantity = 40, ReservedQuantity = 0, LastUpdated = DateTime.UtcNow }
        ];

        return Task.FromResult(items.Where(i => skuFilter is null || i.Sku == skuFilter));
    }
}

public class SampleWarehouseService : IWarehouseService
{
    public Task<bool> IsHealthyAsync(string code) => Task.FromResult(true);
}
