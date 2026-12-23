using InventoryManagement.Domain.Entities;

public class ProductBuilder
{
    private string _name = "Standard Product";
    private decimal _price = 29.99m;
    private int _stockQuantity = 100;
    private Category? _category;

    public ProductBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public ProductBuilder WithPrice(decimal price)
    {
        _price = price;
        return this;
    }

    public ProductBuilder WithStock(int quantity)
    {
        _stockQuantity = quantity;
        return this;
    }

    public ProductBuilder InCategory(string categoryName)
    {
        _category = new Category { Name = categoryName };
        return this;
    }

    public Product Build()
    {
        return new Product
        {
            Name = _name,
            Price = _price,
            StockQuantity = _stockQuantity,
            // Category names are unique, so each product gets its own category
            Category = _category ?? new Category { Name = $"Default {Guid.NewGuid():N}" }
        };
    }
}

public class OrderBuilder
{
    private Customer? _customer;
    private readonly List<OrderItem> _items = new();
    private DateTime _orderDate = DateTime.UtcNow;

    public OrderBuilder ForCustomer(string name, string email)
    {
        _customer = new Customer
        {
            Name = name,
            Email = email
        };
        return this;
    }

    public OrderBuilder WithItem(Product product, int quantity)
    {
        _items.Add(new OrderItem
        {
            Product = product,
            Quantity = quantity,
            UnitPrice = product.Price
        });
        return this;
    }

    public Order Build()
    {
        var order = new Order
        {
            Customer = _customer ?? new Customer
            {
                Name = "Test Customer",
                Email = "test@example.com"
            },
            OrderDate = _orderDate,
            OrderItems = _items
        };

        foreach (var item in _items)
        {
            item.Order = order;
        }

        return order;
    }
}
