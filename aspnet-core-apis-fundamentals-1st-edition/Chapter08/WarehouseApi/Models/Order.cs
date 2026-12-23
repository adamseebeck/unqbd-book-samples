using WarehouseApi.Contracts;

namespace WarehouseApi.Models;

public class Order
{
    public Guid Id { get; set; }
    public string CustomerReference { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public DateTime CreatedDate { get; set; }
    public string? FulfillmentWarehouseCode { get; set; }
    public List<OrderLine> Lines { get; set; } = new();
}

public class OrderLine
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public int RequestedQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int ShippedQuantity { get; set; }
}
