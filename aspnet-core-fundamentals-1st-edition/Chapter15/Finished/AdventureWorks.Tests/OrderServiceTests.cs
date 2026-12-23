public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepoMock;
    private readonly Mock<IInventoryService> _inventoryMock;
    private readonly OrderService _sut;

    public OrderServiceTests()
    {
        _orderRepoMock = new Mock<IOrderRepository>();
        _inventoryMock = new Mock<IInventoryService>();
        _sut = new OrderService(
            _orderRepoMock.Object,
            _inventoryMock.Object);
    }

    [Fact]
    public async Task CreateOrderAsync_WithSufficientInventory_CreatesOrder()
    {
        // Arrange
        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new() { ProductId = 1, Quantity = 5 }]
        };

        _inventoryMock
            .Setup(x => x.CheckAvailabilityAsync(1, 5))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.CreateOrderAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(OrderStatus.Pending, result.Status);
        _orderRepoMock.Verify(
            x => x.AddAsync(It.IsAny<Order>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateOrderAsync_WithInsufficientInventory_ThrowsException()
    {
        // Arrange
        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new() { ProductId = 1, Quantity = 100 }]
        };

        _inventoryMock
            .Setup(x => x.CheckAvailabilityAsync(1, 100))
            .ReturnsAsync(false);

        // Act & Assert
        await Assert.ThrowsAsync<InsufficientInventoryException>(
            () => _sut.CreateOrderAsync(request));
    }
}
