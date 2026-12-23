using WarehouseApi.Contracts;

namespace WarehouseApi.Services;

public record StockAdjustmentResult(
    bool Success,
    StockItemResponse? StockItem,
    string? ErrorMessage,
    bool WasDuplicate = false,
    int StatusCode = 200);

public interface IInventoryService
{
    Task<PagedResult<StockItemResponse>> GetStockAsync(
        PaginationParameters pagination,
        StockFilterParameters filters,
        CancellationToken cancellationToken = default);

    Task<StockItemResponse?> GetStockItemAsync(
        string warehouseCode,
        string productSku,
        CancellationToken cancellationToken = default);

    Task<StockAdjustmentResult> AdjustStockAsync(
        string warehouseCode,
        string productSku,
        int quantityChange,
        string reasonCode,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateStockAsync(
        string warehouseCode,
        string productSku,
        int onHand,
        int reserved,
        int reorderThreshold,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteStockAsync(
        string warehouseCode,
        string productSku,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ProductResponse>> SearchProductsAsync(
        string? searchTerm,
        PaginationParameters pagination,
        CancellationToken cancellationToken = default);
}
