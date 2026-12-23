using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public class OrderProcessingIntegrationTests : IntegrationTestBase
{
    public OrderProcessingIntegrationTests(SqlServerTestFixture fixture)
        : base(fixture) { }

    [Fact]
    public async Task CreateOrder_ReducesProductStock_Correctly()
    {
        // Arrange
        var product = new ProductBuilder()
            .WithName("Wireless Mouse")
            .WithStock(50)
            .Build();

        await Context.Products.AddAsync(product);
        await Context.SaveChangesAsync();

        var order = new OrderBuilder()
            .ForCustomer("Alice Johnson", "alice@example.com")
            .WithItem(product, 5)
            .Build();

        // Act
        Context.Orders.Add(order);
        product.StockQuantity -= 5;
        await Context.SaveChangesAsync();

        // Assert
        var updatedProduct = await Context.Products
            .AsNoTracking()
            .FirstAsync(p => p.Id == product.Id);

        Assert.Equal(45, updatedProduct.StockQuantity);
    }

    [Fact]
    public async Task GetOrdersWithItems_ReturnsCompleteGraph()
    {
        // Arrange
        var product = new ProductBuilder()
            .WithName("Mechanical Keyboard")
            .InCategory("Test Electronics")
            .Build();

        var order = new OrderBuilder()
            .ForCustomer("Bob Smith", "bob@example.com")
            .WithItem(product, 2)
            .Build();

        await Context.Products.AddAsync(product);
        await Context.Orders.AddAsync(order);
        await Context.SaveChangesAsync();

        // Act
        var result = await Context.Orders
            .Include(o => o.OrderItems)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == order.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.OrderItems);
        Assert.Equal("Mechanical Keyboard", result.OrderItems.First().Product.Name);
        Assert.Equal("Test Electronics", result.OrderItems.First().Product.Category.Name);
        Assert.Equal("Bob Smith", result.Customer.Name);
    }

    [Fact]
    public async Task ComplexQuery_GeneratesEfficientSql()
    {
        // Arrange
        var query = Context.Orders
            .Where(o => o.OrderDate > DateTime.UtcNow.AddDays(-30))
            .Include(o => o.OrderItems)
            .ThenInclude(i => i.Product);

        // Inspect SQL without executing to verify translation
        var sql = query.ToQueryString();

        // Assert SQL contains expected JOINs and WHERE clause
        Assert.Contains("JOIN", sql);
        Assert.Contains("WHERE", sql);

        // Execute to verify functionality
        var results = await query.ToListAsync();
        Assert.NotNull(results);
    }
}

public class ConcurrencyTests : IClassFixture<SqlServerTestFixture>
{
    private readonly SqlServerTestFixture _fixture;

    public ConcurrencyTests(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConcurrentStockUpdate_DetectsConflict()
    {
        // This test requires committing to the database to verify optimistic concurrency
        // Requires RowVersion concurrency token configured per Chapter 8
        // It doesn't use the transactional base class to allow persistence of initial state

        using var context1 = _fixture.CreateContext();
        var product = new ProductBuilder()
            .WithName("Gaming Headset")
            .WithStock(10)
            .Build();

        await context1.Products.AddAsync(product);
        await context1.SaveChangesAsync();
        // Commit and dispose context1 to persist the product with initial RowVersion

        using var context2 = _fixture.CreateContext();
        using var context3 = _fixture.CreateContext();

        // Context2 reads and modifies
        var product2 = await context2.Products.FindAsync(product.Id);
        product2!.StockQuantity = 5;

        // Context3 reads and modifies (before context2 saves)
        var product3 = await context3.Products.FindAsync(product.Id);
        product3!.StockQuantity = 8;

        // Context2 saves first
        await context2.SaveChangesAsync();

        // Context3 attempts to save - should throw due to RowVersion mismatch
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            async () => await context3.SaveChangesAsync());
    }
}
