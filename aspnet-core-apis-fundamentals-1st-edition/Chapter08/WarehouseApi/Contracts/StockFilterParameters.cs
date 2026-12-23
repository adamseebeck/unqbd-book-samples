namespace WarehouseApi.Contracts;

public record StockFilterParameters(
    string? WarehouseCode = null,
    string? ProductSku = null,
    int? MinQuantity = null,
    int? MaxQuantity = null,
    string? SortBy = "ProductSku",
    bool SortDescending = false);
