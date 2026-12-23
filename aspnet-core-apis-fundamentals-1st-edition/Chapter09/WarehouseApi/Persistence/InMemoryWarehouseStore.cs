using WarehouseApi.Models;

namespace WarehouseApi.Persistence;

public class InMemoryWarehouseStore
{
    private readonly List<Product> _products = new();
    private readonly List<Warehouse> _warehouses = new();
    private readonly List<StockItem> _stockItems = new();
    private readonly List<Order> _orders = new();
    private readonly List<StockAdjustment> _adjustments = new();

    public List<Product> Products => _products;
    public List<Warehouse> Warehouses => _warehouses;
    public List<StockItem> StockItems => _stockItems;
    public List<Order> Orders => _orders;
    public List<StockAdjustment> Adjustments => _adjustments;
}
