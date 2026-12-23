public class StockItem
{
    public Guid Id { get; set; }
    public string ProductSku { get; set; } = string.Empty;
    public string WarehouseCode { get; set; } = string.Empty;
    public int OnHand { get; set; }
    public int Reserved { get; set; }
    public int ReorderThreshold { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Product Product { get; set; } = null!;
    public Warehouse Warehouse { get; set; } = null!;
}
