using System.ComponentModel.DataAnnotations;

public record StockQueryFilter(
    string? Sku,
    string? WarehouseCode,
    bool? BelowReorderThreshold,
    [Range(1, 100000)] int PageNumber = 1,
    [Range(1, 100)] int PageSize = 50);
