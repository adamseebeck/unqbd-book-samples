namespace InventoryManagement.Application;

public class InventoryDashboardDto
{
    public List<LowStockItemDto> LowStockItems { get; set; } = new();
    public List<RecentOrderDto> RecentOrders { get; set; } = new();
}

public class LowStockItemDto
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Stock { get; set; }
}

public class RecentOrderDto
{
    public int OrderId { get; set; }
    public decimal Total { get; set; }
    public int ItemCount { get; set; }
}

public class OrderDetailDto
{
    public int OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public List<OrderLineDto> Items { get; set; } = new();
}

public class OrderLineDto
{
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
