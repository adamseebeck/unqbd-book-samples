using System.ComponentModel.DataAnnotations;

namespace WarehouseApi.Contracts;

public record ProductSearchRequest(
    string? SearchTerm,
    [Range(1, 100000)] int Page = 1,
    [Range(1, 100)] int PageSize = 20);

public record CreateProductRequest(
    [ValidSku] string Sku,
    [StringLength(100)] string Name,
    [StringLength(500)] string Description,
    [Range(0.01, 999999.99)] decimal UnitPrice);

public record UpdateProductRequest(
    [StringLength(100)] string Name,
    [StringLength(500)] string Description,
    [Range(0.01, 999999.99)] decimal UnitPrice);

public record StockAdjustmentRequest(
    int QuantityChange,
    [ValidReasonCode] string ReasonCode,
    int? ReorderThreshold = null);

public record CreateOrderLineRequest(
    string Sku,
    int Quantity);

public record CreateOrderRequest(
    [StringLength(100)] string CustomerReference,
    List<CreateOrderLineRequest> Lines);
