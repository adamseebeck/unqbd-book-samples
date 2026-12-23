using NSubstitute;

public class OrderServiceNSubstituteTests
{
    [Fact]
    public async Task CreateOrderAsync_WithSufficientInventory_CreatesOrder()
    {
        // Arrange
        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new() { ProductId = 1, Quantity = 5 }]
        };
        var orderRepoSub = Substitute.For<IOrderRepository>();
        var inventorySub = Substitute.For<IInventoryService>();
        inventorySub.CheckAvailabilityAsync(1, 5).Returns(true);

        var sut = new OrderService(orderRepoSub, inventorySub);

        // Act
        var result = await sut.CreateOrderAsync(request);

        // Assert
        Assert.Equal(OrderStatus.Pending, result.Status);
        await orderRepoSub.Received(1).AddAsync(Arg.Any<Order>());
    }
}
