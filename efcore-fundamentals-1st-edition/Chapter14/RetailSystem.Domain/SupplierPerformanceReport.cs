namespace RetailSystem.Domain;

public class SupplierPerformanceReport
{
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public double AverageFulfillmentDays { get; set; }
}
