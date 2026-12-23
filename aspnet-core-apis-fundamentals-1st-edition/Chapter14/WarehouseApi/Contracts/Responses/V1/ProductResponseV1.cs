namespace WarehouseApi.Contracts.Responses.V1;

public record ProductResponseV1(
    string Sku,
    string Name,
    string Description,
    decimal UnitPrice,
    bool IsActive
)
{
    // XmlSerializer needs a parameterless constructor
    public ProductResponseV1() : this("", "", "", 0m, false) { }
}
