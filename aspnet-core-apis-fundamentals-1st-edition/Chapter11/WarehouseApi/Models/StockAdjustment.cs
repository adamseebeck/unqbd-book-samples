public class StockAdjustment
{
    public Guid Id { get; set; }
    public Guid StockItemId { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public int QuantityChange { get; set; }
    public DateTime AdjustedAt { get; set; }
    public int ReservedChange { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;

    public StockItem StockItem { get; set; } = null!;
}
