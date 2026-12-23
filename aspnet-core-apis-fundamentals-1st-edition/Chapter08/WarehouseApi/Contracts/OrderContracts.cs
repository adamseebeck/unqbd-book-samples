using System.ComponentModel.DataAnnotations;

namespace WarehouseApi.Contracts;

public enum OrderStatus
{
    Pending,
    Allocated,
    Fulfilled,
    Cancelled
}

public record OrderLineRequest(
    [Required]
    [ValidSku]
    string Sku,

    [Required]
    [Range(1, 10000)]
    int Quantity
);

public record CreateOrderRequest(
    [Required]
    [StringLength(50)]
    string CustomerReference,

    [Required]
    [StringLength(10, MinimumLength = 3)]
    string FulfillmentWarehouseCode,

    [Required]
    [MinLength(1)]
    IReadOnlyList<OrderLineRequest> Lines
);

public record UpdateStatusRequest(
    [Required] OrderStatus? NewStatus
);

public record OrderLineResponse(
    string Sku,
    int RequestedQuantity,
    int ReservedQuantity,
    int ShippedQuantity
);

public record OrderResponse(
    Guid Id,
    string CustomerReference,
    OrderStatus Status,
    DateTime CreatedDate,
    string? FulfillmentWarehouseCode,
    IReadOnlyList<OrderLineResponse> Lines
);
