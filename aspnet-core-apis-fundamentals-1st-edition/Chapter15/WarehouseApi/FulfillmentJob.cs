public record FulfillmentJob(
    Guid OrderId,
    string CorrelationId,
    DateTimeOffset EnqueuedAt,
    string TargetWarehouseCode);
