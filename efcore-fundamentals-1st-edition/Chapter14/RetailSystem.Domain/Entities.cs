namespace RetailSystem.Domain;

public abstract class BaseEntity
{
    public int Id { get; set; }
}

public class Customer : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public Address ShippingAddress { get; set; } = null!;
    public Address BillingAddress { get; set; } = null!;
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public Money UnitPrice { get; set; }
    public int StockQuantity { get; set; }
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
}

public class Order : BaseEntity
{
    public DateTime OrderDate { get; set; }
    public DateTime? ShippedDate { get; set; }
    public OrderStatus Status { get; set; }
    public Money TotalAmount { get; set; }
    public ICollection<PaymentMethod> Payments { get; set; } = new List<PaymentMethod>();
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
