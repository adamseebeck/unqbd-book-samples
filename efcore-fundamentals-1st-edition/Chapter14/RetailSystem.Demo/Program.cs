using Microsoft.EntityFrameworkCore;
using RetailSystem.Data;
using RetailSystem.Domain;

// Pass another connection string as the first argument to use a different SQL Server.
// WARNING: the database named in it is deleted and created again.
var connectionString = args.Length > 0
    ? args[0]
    : "Server=(localdb)\\MSSQLLocalDB;Database=RetailSystemDemo;Trusted_Connection=True";

var options = new DbContextOptionsBuilder<RetailSystemDbContext>()
    .UseSqlServer(connectionString)
    .Options;

// Start with an empty demo database each time
await using (var context = new RetailSystemDbContext(options))
{
    await context.Database.EnsureDeletedAsync();
    await context.Database.EnsureCreatedAsync();

    var supplier = new Supplier { Name = "Contoso Supply" };
    var keyboard = new Product
    {
        Name = "Keyboard",
        UnitPrice = new Money(49.99m, "USD"),
        StockQuantity = 25,
        Supplier = supplier
    };
    var mouse = new Product
    {
        Name = "Mouse",
        UnitPrice = new Money(19.99m, "USD"),
        StockQuantity = 40,
        Supplier = supplier
    };

    var customer = new Customer
    {
        Name = "Sample Customer",
        ShippingAddress = new Address("1 Main Street", "Orlando", "32801", "USA"),
        BillingAddress = new Address("1 Main Street", "Orlando", "32801", "USA")
    };
    customer.Orders.Add(new Order
    {
        OrderDate = DateTime.UtcNow,
        Status = OrderStatus.Pending,
        TotalAmount = new Money(99.98m, "USD"),
        Items = { new OrderItem { Product = keyboard, Quantity = 2, UnitPrice = 49.99m } },
        Payments =
        {
            new CreditCardPayment
            {
                Amount = 99.98m,
                ProcessedDate = DateTime.UtcNow,
                PaymentToken = "sample-token",
                CardLastFour = "4242",
                CardHolderName = "Sample Customer",
                ExpiryDate = new DateTime(2030, 12, 31)
            }
        }
    });

    context.AddRange(customer, mouse);
    await context.SaveChangesAsync();
}

// Remove a product and an order, together with the rows loaded with the order
await using (var context = new RetailSystemDbContext(options))
{
    var mouse = await context.Products.SingleAsync(p => p.Name == "Mouse");
    var order = await context.Orders
        .Include(o => o.Items)
        .Include(o => o.Payments)
        .SingleAsync();

    context.Products.Remove(mouse);
    context.Orders.Remove(order);
    await context.SaveChangesAsync();
}

// Read the rows back
await using (var context = new RetailSystemDbContext(options))
{
    Console.WriteLine($"Products in normal queries: {await context.Products.CountAsync()}");
    Console.WriteLine($"Orders in normal queries: {await context.Orders.CountAsync()}");

    var deletedProduct = await context.Products
        .IgnoreQueryFilters()
        .SingleAsync(p => EF.Property<bool>(p, "IsDeleted"));
    Console.WriteLine($"Still in the table, marked as deleted: {deletedProduct.Name}");

    var deletedOrder = await context.Orders
        .IgnoreQueryFilters()
        .Include(o => o.Items)
        .Include(o => o.Payments)
        .SingleAsync(o => EF.Property<bool>(o, "IsDeleted"));
    Console.WriteLine(
        $"Deleted order {deletedOrder.Id} kept {deletedOrder.Items.Count} item(s) " +
        $"and {deletedOrder.Payments.Count} payment(s)");
}
