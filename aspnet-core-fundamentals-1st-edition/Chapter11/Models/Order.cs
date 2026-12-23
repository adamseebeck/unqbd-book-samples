public class Order
{
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public OrderStatus Status { get; private set; }
    public string? CancellationReason { get; private set; }
    public ICollection<OrderItem> Items { get; private set; } = new List<OrderItem>();

    private Order() { } // Used by EF Core when it loads an order

    public Order(Guid customerId, IEnumerable<OrderItem> items)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        CreatedAt = DateTime.UtcNow;
        Status = OrderStatus.Pending;

        foreach (var item in items)
        {
            Items.Add(item);
        }
    }

    public void StartProcessing()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException("Only pending orders can be processed");

        Status = OrderStatus.Processing;
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Shipped)
            throw new InvalidOperationException("Cannot cancel shipped order");

        Status = OrderStatus.Cancelled;
        CancellationReason = reason;
    }
}

public class OrderItem
{
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    private OrderItem() { }

    public OrderItem(Guid productId, string productName, int quantity, decimal unitPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        Id = Guid.NewGuid();
        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

public class Product
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public enum OrderStatus { Pending, Processing, Shipped, Cancelled }

// The caller sends no name or price: the service reads both from the Products table
public record OrderItemDto(Guid ProductId, int Quantity);
public record OrderResult(Guid OrderId, DateTime CreatedAt);
public record CreateOrderRequest(Guid CustomerId, List<OrderItemDto> Items);
