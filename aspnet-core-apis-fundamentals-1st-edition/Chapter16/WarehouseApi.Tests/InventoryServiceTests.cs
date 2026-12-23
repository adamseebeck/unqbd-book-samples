using Xunit;

public class InventoryServiceTests
{
    private readonly FakeStockRepository _repository;
    private readonly InventoryService _service;

    public InventoryServiceTests()
    {
        _repository = new FakeStockRepository();
        _service = new InventoryService(_repository);
    }

    [Fact]
    public async Task ReserveStockAsync_WithSufficientQuantity_UpdatesReservedAmount()
    {
        // Arrange
        var stock = new StockItem
        {
            Id = Guid.NewGuid(),
            ProductSku = "SKU-123",
            WarehouseCode = "WH-01",
            OnHandQuantity = 100,
            ReservedQuantity = 0
        };
        _repository.Seed(stock);

        // Act
        var result = await _service.ReserveStockAsync(
            "SKU-123", "WH-01", 10, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        var updated = await _repository.GetByProductAndWarehouseAsync(
            "SKU-123", "WH-01");
        Assert.Equal(10, updated!.ReservedQuantity);
    }

    [Fact]
    public async Task ReserveStockAsync_WithInsufficientQuantity_ReturnsFailure()
    {
        // Arrange
        var stock = new StockItem
        {
            Id = Guid.NewGuid(),
            ProductSku = "SKU-456",
            WarehouseCode = "WH-01",
            OnHandQuantity = 5,
            ReservedQuantity = 0
        };
        _repository.Seed(stock);

        // Act
        var result = await _service.ReserveStockAsync(
            "SKU-456", "WH-01", 10, CancellationToken.None);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Insufficient stock", result.ErrorMessage);
    }
}
