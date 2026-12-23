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
    [Required] string Sku,
    [Range(1, int.MaxValue)] int Quantity
);

public record CreateOrderRequest(
    [Required]
    [StringLength(50)]
    string CustomerReference,

    [StringLength(10)]
    string? FulfillmentWarehouseCode,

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
