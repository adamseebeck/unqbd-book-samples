namespace WarehouseApi.Services;

public class InventoryItem
{
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int ReservedQuantity { get; set; }
    public DateTime LastUpdated { get; set; }
}
