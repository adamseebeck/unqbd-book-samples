public record ReservationResponse(
    bool Success,
    string Sku,
    int ReservedQuantity,
    int AvailableStock,
    string? ErrorCode = null);
