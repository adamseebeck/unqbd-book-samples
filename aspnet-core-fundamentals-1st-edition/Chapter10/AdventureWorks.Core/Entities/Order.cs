using System.ComponentModel.DataAnnotations.Schema;

namespace AdventureWorks.Core.Entities;

public class Order
{
    private Order() { } // Used by EF Core

    public Guid Id { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public DateTime OrderDate { get; private set; }
    public string? Notes { get; private set; }

    public Guid CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;
    public List<OrderItem> OrderItems { get; private set; } = [];

    public byte[] RowVersion { get; private set; } = [];

    public static Order Create(Guid customerId, string orderNumber)
    {
        return new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = orderNumber,
            OrderDate = DateTime.UtcNow,
            CustomerId = customerId
        };
    }

    public void AddItem(Guid productId, int quantity, decimal unitPrice)
    {
        OrderItems.Add(new OrderItem
        {
            ProductId = productId,
            Quantity = quantity,
            UnitPrice = unitPrice
        });
    }

    public void UpdateDetails(string orderNumber, string? notes)
    {
        OrderNumber = orderNumber;
        Notes = notes;
    }
}

public class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }
}
