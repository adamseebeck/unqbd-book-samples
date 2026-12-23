namespace WarehouseApi.Contracts;

public record StockAdjustmentRequest(
    int QuantityChange,
    string ReasonCode);

public record UpdateStockRequest(
    int OnHand,
    int Reserved,
    int ReorderThreshold);

public record ProductSearchRequest(
    string? SearchTerm,
    int PageNumber = 1,
    int PageSize = 10);
