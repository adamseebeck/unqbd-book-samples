namespace WarehouseApi.Contracts;

public record CreateProductRequest(
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice);

public record UpdateProductRequest(
    string Name,
    string? Description,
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
