namespace InventoryManagement.Data.Reporting;

public class OrderOverviewDto
{
    public int OrderId { get; set; }
    public decimal TotalAmount { get; set; }
    public List<OrderOverviewItemDto> Items { get; set; } = new();
}

public class OrderOverviewItemDto
{
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public class InventoryReportDto
{
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int ReorderPoint { get; set; }
}

public class ProductMovementDto
{
    public int TransactionId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string TransactionType { get; set; } = string.Empty;
}
