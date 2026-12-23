using System.ComponentModel.DataAnnotations;

namespace WarehouseApi.Contracts;

public record CreateProductRequest(
    [Required]
    [ValidSku]
    string Sku,

    [Required]
    [StringLength(100, MinimumLength = 2)]
    string Name,

    [StringLength(500)]
    string? Description,

    [Required]
    [Range(0.01, 999999.99)]
    decimal UnitPrice
);

public record UpdateProductRequest(
    [Required]
    [StringLength(100, MinimumLength = 2)]
    string Name,

    [StringLength(500)]
    string? Description,

    [Range(0.01, 999999.99)]
    decimal UnitPrice,

    bool IsActive);

public record ProductResponse(
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice,
    bool IsActive);

public record ProductSearchParameters(
    string? SearchTerm,
    int Page = 1,
    int PageSize = 20);
