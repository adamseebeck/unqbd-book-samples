using System.Net;
using System.Net.Http.Json;
using InventoryManagement.API.Models;
using InventoryManagement.Domain.Entities;

public class OrdersApiTests : IClassFixture<SqlServerTestFixture>, IDisposable
{
    private readonly HttpClient _client;
    private readonly SqlServerTestFixture _fixture;
    private readonly CustomWebApplicationFactory _factory;

    public OrdersApiTests(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
        _factory = new CustomWebApplicationFactory(fixture.GetConnectionString());
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task PostOrder_ReturnsCreatedWithLocation()
    {
        // Arrange
        var product = new ProductBuilder().WithStock(100).Build();
        var customer = new Customer { Name = "Test Customer", Email = "test@example.com" };
        using (var seedContext = _fixture.CreateContext())
        {
            await seedContext.Products.AddAsync(product);
            await seedContext.Customers.AddAsync(customer);
            await seedContext.SaveChangesAsync();
        }

        var orderDto = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items = new List<OrderItemRequest>
            {
                new() { ProductId = product.Id, Quantity = 2 }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/orders", orderDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    public void Dispose()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }
}
