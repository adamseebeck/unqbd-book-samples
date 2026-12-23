using RetailInventory.Domain.Entities;

namespace RetailInventory.Api.Services;

public class OrderItemDto
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public class OrderStatusUpdateDto
{
    public int OrderId { get; set; }
    public OrderStatus NewStatus { get; set; }
}

public class ProductImportDto
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
}

public class CreateOrderRequest
{
    public int CustomerId { get; set; }
    public string ShippingAddress { get; set; } = string.Empty;
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemUpdateDto
{
    public int ItemId { get; set; }
    public int NewQuantity { get; set; }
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
