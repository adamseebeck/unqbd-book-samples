using System.ComponentModel.DataAnnotations;

namespace AdventureWorks.Core.Models;

public class CreateOrderRequest
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    [MinLength(1)]
    public List<OrderItemDto> Items { get; set; } = [];
}

public class OrderItemDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }
}

public record OrderDetailsDto(int Id, int CustomerId, OrderStatus Status, List<OrderItemDto> Items);

public enum PaymentResult { Accepted, Declined }

public class InsufficientInventoryException(int productId)
    : Exception($"Not enough stock for product {productId}.");
