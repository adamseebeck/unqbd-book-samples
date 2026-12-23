public class Order
{
    public Guid Id { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public DateTime DeliveryDate { get; set; }
    public Money TotalAmount { get; set; } = null!;
    public List<LineItem> LineItems { get; set; } = new();
    public string? PurchaseOrderFilePath { get; set; }
}

public class LineItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public Money UnitPrice { get; set; } = null!;
}
