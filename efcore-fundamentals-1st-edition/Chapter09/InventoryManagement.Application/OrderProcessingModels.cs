namespace InventoryManagement.Application;

public class OrderItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public class OrderResult
{
    public bool IsSuccess { get; private set; }
    public int OrderId { get; private set; }
    public string ErrorMessage { get; private set; } = string.Empty;

    public static OrderResult Success(int orderId) =>
        new() { IsSuccess = true, OrderId = orderId };

    public static OrderResult Failure(string message) =>
        new() { IsSuccess = false, ErrorMessage = message };
}
