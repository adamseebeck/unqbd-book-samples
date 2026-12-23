namespace WarehouseApi.Contracts.Responses.V1;

public record OrderResponseV1(
    Guid OrderId,
    string CustomerReference,
    string Status,
    DateTime CreatedDate
)
{
    // XmlSerializer needs a parameterless constructor
    public OrderResponseV1() : this(Guid.Empty, "", "", default) { }
}
