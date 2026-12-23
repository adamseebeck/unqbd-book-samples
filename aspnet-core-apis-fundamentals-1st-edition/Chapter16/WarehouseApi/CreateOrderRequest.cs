using System.ComponentModel.DataAnnotations;

public class CreateOrderRequest
{
    public string CustomerReference { get; set; } = string.Empty;
    public string WarehouseCode { get; set; } = string.Empty;
    public List<OrderLineRequest> Lines { get; set; } = new();
}
