[CollectionDefinition("IntegrationTests")]
public class IntegrationTestCollection : ICollectionFixture<DatabaseFixture> { }

[Collection("IntegrationTests")]
public class OrderApiTests : IDisposable
{
    private readonly HttpClient _client;
    private readonly DatabaseFixture _fixture;
    private readonly AdventureWorksDbContext _context;
    private readonly IServiceScope _scope;

    public OrderApiTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Client;

        // Create scoped context for test assertions
        _scope = _fixture.Services.CreateScope();
        _context = _scope.ServiceProvider
            .GetRequiredService<AdventureWorksDbContext>();
    }

    public void Dispose()
    {
        _scope?.Dispose();
    }

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsCreated()
    {
        // Arrange
        await _fixture.ResetStateAsync();

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = new List<OrderItemDto>
            {
                new() { ProductId = 1, Quantity = 2 }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/orders", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync();

        Assert.NotNull(order);
        Assert.Single(order.Items);
    }

    [Fact]
    public async Task GetOrder_ExistingOrder_ReturnsOrderDetails()
    {
        // Arrange
        await _fixture.ResetStateAsync();

        var order = new Order
        {
            CustomerId = 1,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync($"/api/orders/{order.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<OrderDetailsDto>();
        Assert.Equal(order.Id, result.Id);
    }

    [Fact]
    public async Task DeleteOrder_AdminUser_ReturnsNoContent()
    {
        // Arrange
        await _fixture.ResetStateAsync();

        var order = new Order { CustomerId = 1, Status = OrderStatus.Pending };
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        // Act
        var response = await _client.DeleteAsync($"/api/orders/{order.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var deleted = await _context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == order.Id);
        Assert.Null(deleted);
    }

    [Fact]
    public async Task CreateOrder_WithMockedPaymentService_ReturnsCreated()
    {
        // Arrange
        await _fixture.ResetStateAsync();

        var paymentMock = new Mock<IPaymentService>();
        paymentMock.Setup(x => x.ProcessAsync(It.IsAny<decimal>()))
            .ReturnsAsync(PaymentResult.Accepted);

        var client = _fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddScoped<IPaymentService>(_ => paymentMock.Object);
            });
        }).CreateClient();

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = new List<OrderItemDto> { new() { ProductId = 1, Quantity = 1 } }
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/orders", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
