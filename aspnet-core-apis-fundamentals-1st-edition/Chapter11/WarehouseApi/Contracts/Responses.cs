namespace WarehouseApi.Contracts;

public record ProductDto(
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice,
    bool IsActive);

public record StockItemDto(
    string WarehouseCode,
    string Sku,
    int OnHand,
    int Reserved,
    int Available,
    int ReorderThreshold);

public record OrderLineDto(
    Guid Id,
    string Sku,
    int RequestedQuantity,
    int ReservedQuantity,
    int ShippedQuantity);

public record OrderDto(
    Guid Id,
    string? CustomerReference,
    OrderStatus Status,
    DateTime CreatedDate,
    string? FulfillmentWarehouseCode,
    IReadOnlyList<OrderLineDto> Lines);
