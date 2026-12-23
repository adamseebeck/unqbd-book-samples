namespace WarehouseApi.Services;

public class OrderDetail
{
    public Guid OrderId { get; set; }
    public string CustomerReference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string FulfillmentWarehouseCode { get; set; } = string.Empty;
    public decimal TotalValue { get; set; }
}
