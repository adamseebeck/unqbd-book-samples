namespace WarehouseApi.Models;

public record StockItemDto(
    string Sku,
    string WarehouseCode,
    int OnHandQuantity);
