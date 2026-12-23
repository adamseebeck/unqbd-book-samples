namespace InventoryManagement.Domain.Entities
{
    public class Product
    {
        public DateTime? LastPriceUpdate { get; set; }

        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public bool IsActive { get; set; } = true;
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;
        public int ReorderPoint { get; set; }
        public int? SupplierId { get; set; }
        public Supplier? Supplier { get; set; }
        public DateTime? LastRestocked { get; set; }
        public DateTime? LastModified { get; set; }

        public ICollection<ProductCategory> ProductCategories { get; set; } = new List<ProductCategory>();

        // Concurrency token
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }

    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<Product> Products { get; set; } = new List<Product>();
        public ICollection<ProductCategory> ProductCategories { get; set; } = new List<ProductCategory>();
    }

    public class Supplier
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public SupplierPriority Priority { get; set; }
        public Address? Address { get; set; }
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public enum SupplierPriority
    {
        Normal,
        High
    }

    public class Address
    {
        public string Street { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string PostalCode { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
    }

    public class ProductCategory
    {
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        // Payload data
        public int StockThreshold { get; set; }
        public DateTime AddedDate { get; set; }
    }

    public class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public CustomerStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

        // Reference to dependent entity
        public CustomerProfile? Profile { get; set; }

        // Concurrency token
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }

    public enum CustomerStatus
    {
        Active,
        Inactive,
        Suspended
    }

    public class CustomerProfile
    {
        public int Id { get; set; }
        public string LoyaltyTier { get; set; } = string.Empty;
        public string PreferredStore { get; set; } = string.Empty;

        // Foreign key and navigation back to principal
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;
    }

    public class Order
    {
        public Address? ShippingAddress { get; set; }
        public ICollection<PaymentDetail> PaymentDetails { get; set; } = new List<PaymentDetail>();

        public int Id { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;
        public DateTime OrderDate { get; set; }
        public OrderStatus Status { get; set; }
        public decimal TotalAmount { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        // Concurrency token
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public void CalculateTotal()
        {
            TotalAmount = OrderItems.Sum(i => i.Quantity * i.UnitPrice);
        }
    }

    public enum OrderStatus
    {
        Pending,
        Shipped,
        Delivered,
        Cancelled
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        // Foreign key properties
        public int OrderId { get; set; }
        public int ProductId { get; set; }

        // Navigation properties
        public Order Order { get; set; } = null!;
        public Product Product { get; set; } = null!;
    }

    public class PaymentDetail
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class InventoryTransaction
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        public int Quantity { get; set; }
        public string Type { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
        public bool IsArchived { get; set; }
    }

    public class InventoryAuditLog
    {
        public int Id { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
