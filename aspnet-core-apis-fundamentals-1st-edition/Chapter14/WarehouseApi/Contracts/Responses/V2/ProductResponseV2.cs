namespace WarehouseApi.Contracts.Responses.V2;

public record ProductResponseV2(
    string Sku,
    string Name,
    string Description,
    decimal UnitPrice,
    bool IsActive,
    string Category,
    DateTime? LastRestockedDate
)
{
    // XmlSerializer needs a parameterless constructor
    public ProductResponseV2() : this("", "", "", 0m, false, "", null) { }
}
