namespace WarehouseApi.Models;

public class Product
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public bool IsActive { get; set; }
}

public class Warehouse
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class StockItem
{
    public string WarehouseCode { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int OnHand { get; set; }
    public int Reserved { get; set; }
    public int ReorderThreshold { get; set; }
}

public enum OrderStatus
{
    Pending,
    Allocated,
    Fulfilled,
    Cancelled
}

public class Order
{
    public Guid Id { get; set; }
    public string CustomerReference { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public DateTime CreatedDate { get; set; }
    public string? FulfillmentWarehouse { get; set; }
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

public class StockAdjustment
{
    public Guid Id { get; set; }
    public string WarehouseCode { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int QuantityChange { get; set; }
    public int PreviousOnHand { get; set; }
    public int NewOnHand { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
