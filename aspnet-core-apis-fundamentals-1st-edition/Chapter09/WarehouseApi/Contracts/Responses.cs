using WarehouseApi.Models;

namespace WarehouseApi.Contracts;

public record ProductDto(
    string Sku,
    string Name,
    string Description,
    decimal UnitPrice,
    bool IsActive);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNextPage => Page < TotalPages;
}

public record StockItemDto(
    string WarehouseCode,
    string Sku,
    int OnHand,
    int Reserved,
    int Available,
    int ReorderThreshold);

public record StockAdjustmentDto(
    Guid Id,
    string WarehouseCode,
    string Sku,
    int QuantityChange,
    int PreviousOnHand,
    int NewOnHand,
    string ReasonCode,
    DateTime Timestamp);

public record OrderLineDto(
    Guid Id,
    string Sku,
    int RequestedQuantity,
    int ReservedQuantity,
    int ShippedQuantity);

public record OrderDto(
    Guid Id,
    string CustomerReference,
    OrderStatus Status,
    DateTime CreatedDate,
    string? FulfillmentWarehouse,
    IReadOnlyList<OrderLineDto> Lines);
