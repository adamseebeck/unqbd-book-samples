using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class OrdersControllerTests : IClassFixture<WarehouseApiFactory>
{
    private readonly HttpClient _client;
    private readonly WarehouseApiFactory _factory;

    public OrdersControllerTests(WarehouseApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateOrder_WithValidRequest_CreatesOrderAndReservesStock()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();

        db.Products.Add(new Product
        {
            Sku = "SKU-ORDER",
            Name = "Test Product",
            UnitPrice = 10.00m,
            IsActive = true
        });
        db.StockItems.Add(new StockItem
        {
            Id = Guid.NewGuid(),
            ProductSku = "SKU-ORDER",
            WarehouseCode = "WH-01",
            OnHandQuantity = 100,
            ReservedQuantity = 0
        });
        await db.SaveChangesAsync();

        var request = new CreateOrderRequest
        {
            CustomerReference = "CUST-123",
            WarehouseCode = "WH-01",
            Lines = new List<OrderLineRequest>
            {
                new() { ProductSku = "SKU-ORDER", Quantity = 5 }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/orders", request);

        // Assert
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(order);
        Assert.Equal("CUST-123", order.CustomerReference);

        // Verify database state
        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
        var stock = await verifyDb.StockItems
            .FirstAsync(s => s.ProductSku == "SKU-ORDER");
        Assert.Equal(5, stock.ReservedQuantity);
    }
}
