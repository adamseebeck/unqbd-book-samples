using System.ComponentModel.DataAnnotations;

public class StockItem
{
    public Guid Id { get; set; }
    public string ProductSku { get; set; } = string.Empty;
    public string WarehouseCode { get; set; } = string.Empty;
    public int OnHandQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int ReorderThreshold { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
