public record StockItemDto(
    Guid Id,
    string ProductSku,
    string WarehouseCode,
    int OnHandQuantity,
    int ReservedQuantity);
