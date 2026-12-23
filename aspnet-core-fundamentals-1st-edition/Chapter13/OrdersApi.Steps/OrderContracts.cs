public record OrderDto(
    Guid Id,
    string CustomerName,
    DateTime OrderDate,
    IReadOnlyList<OrderLineItemDto> Items,
    decimal TotalAmount);

public record OrderLineItemDto(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice);

public record CreateOrderRequest(
    string CustomerName,
    IReadOnlyList<CreateOrderLineItemRequest> Items);

public record CreateOrderLineItemRequest(
    Guid ProductId,
    int Quantity);
