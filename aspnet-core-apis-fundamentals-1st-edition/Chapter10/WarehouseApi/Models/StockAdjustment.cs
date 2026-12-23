public class StockAdjustment
{
    public Guid Id { get; set; }
    public Guid StockItemId { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public int QuantityChange { get; set; }
    public DateTime AdjustedAt { get; set; }

    public StockItem StockItem { get; set; } = null!;
}
