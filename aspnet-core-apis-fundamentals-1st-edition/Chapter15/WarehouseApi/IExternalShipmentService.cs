public interface IExternalShipmentService
{
    Task<ShipmentConfirmation> CreateShipmentAsync(
        Guid orderId,
        string warehouseCode,
        CancellationToken cancellationToken = default);
}

public record ShipmentConfirmation(string ShipmentId, DateTimeOffset ConfirmedAt, string TrackingNumber);
