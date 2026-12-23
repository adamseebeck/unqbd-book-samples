namespace WarehouseApi.Models;

public record StockAdjustmentRequest(
    string Sku,
    string WarehouseCode,
    int Quantity,
    string ReasonCode);
