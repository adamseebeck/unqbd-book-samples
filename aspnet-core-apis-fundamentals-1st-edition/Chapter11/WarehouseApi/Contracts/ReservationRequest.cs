public record ReservationRequest(
    Guid OrderId,
    string Sku,
    string WarehouseCode,
    int Quantity);
