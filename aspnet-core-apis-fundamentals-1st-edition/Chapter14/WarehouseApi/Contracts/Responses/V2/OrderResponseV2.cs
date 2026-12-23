namespace WarehouseApi.Contracts.Responses.V2;

public record OrderResponseV2(
    Guid OrderId,
    string CustomerReference,
    string Status,
    DateTime CreatedDate,
    string FulfillmentWarehouseCode,
    decimal TotalValue
)
{
    // XmlSerializer needs a parameterless constructor
    public OrderResponseV2() : this(Guid.Empty, "", "", default, "", 0m) { }
}
