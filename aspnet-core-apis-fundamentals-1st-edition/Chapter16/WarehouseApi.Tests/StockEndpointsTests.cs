using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class StockEndpointsTests : IClassFixture<WarehouseApiFactory>
{
    private readonly HttpClient _client;
    private readonly WarehouseApiFactory _factory;

    public StockEndpointsTests(WarehouseApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetStockByWarehouse_ReturnsOk_WithStockItems()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
        db.StockItems.Add(new StockItem
        {
            Id = Guid.NewGuid(),
            ProductSku = "SKU-TEST",
            WarehouseCode = "WH-01",
            OnHandQuantity = 50
        });
        await db.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync("/api/v1/warehouses/WH-01/stock");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<StockItemDto>>();
        Assert.Single(items!);
        Assert.Equal("SKU-TEST", items![0].ProductSku);
    }
}
