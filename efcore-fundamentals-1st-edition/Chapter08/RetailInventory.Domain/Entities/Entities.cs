namespace RetailInventory.Domain.Entities
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;
        public string Sku { get; set; } = string.Empty;
        public DateTime? LastRestocked { get; set; }
        public DateTime? LastModified { get; set; }

        // Concurrency token
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        public bool IsActive { get; set; } = true;
        public ICollection<ProductCategory> ProductCategories { get; set; } = new List<ProductCategory>();
    }

    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<Product> Products { get; set; } = new List<Product>();
        public ICollection<ProductCategory> ProductCategories { get; set; } = new List<ProductCategory>();
    }

    public class Customer
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public CustomerStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

        // Reference to dependent entity
        public CustomerProfile? Profile { get; set; }
    }

    public enum CustomerStatus
    {
        Active,
        Inactive,
        Suspended
    }

    public class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public OrderStatus Status { get; set; }
        public string ShippingAddress { get; set; } = string.Empty;
        public DateTime? ModifiedDate { get; set; }
    }

    public enum OrderStatus
    {
        Pending,
        Shipped,
        Cancelled
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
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

    public class CustomerProfile
    {
        public int Id { get; set; }
        public string LoyaltyTier { get; set; } = string.Empty;
        public string PreferredStore { get; set; } = string.Empty;

        // Foreign key and navigation back to principal
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;
    }
}
