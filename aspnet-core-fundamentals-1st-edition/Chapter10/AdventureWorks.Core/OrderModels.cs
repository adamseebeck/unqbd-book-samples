using System.ComponentModel.DataAnnotations;

namespace AdventureWorks.Core;

public record OrderItemRequest(Guid ProductId, [Range(1, 1000)] int Quantity);
public record CreateOrderRequest(
    [Required, MaxLength(50)] string OrderNumber,
    [Required, MinLength(1)] List<OrderItemRequest> Items);
public record UpdateOrderRequest(
    [Required, MaxLength(50)] string OrderNumber,
    string? Notes,
    [Required] byte[] RowVersion);

public class OrderSummary
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
}

public class OrderDetails
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public byte[] RowVersion { get; set; } = []; // Send this back when updating the order
    public List<OrderItemDetails> Items { get; set; } = [];
}

public class OrderItemDetails
{
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
