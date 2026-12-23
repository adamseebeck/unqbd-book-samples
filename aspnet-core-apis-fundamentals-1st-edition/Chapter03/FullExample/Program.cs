// Program.cs configuration
var builder = WebApplication.CreateBuilder(args);

// Lifetime configuration
builder.Services.AddSingleton<IWarehouseRepository, InMemoryWarehouseRepository>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddSingleton<FixedWarehouseService>();

// Factory registration
builder.Services.AddSingleton<IStockAlertService>(sp =>
{
    var client = new HttpClient { BaseAddress = new Uri("https://alerts.warehouse.com") };
    return new StockAlertService(client);
});

// Anti-pattern registration (commented out to prevent startup failure)
// builder.Services.AddSingleton<CaptiveDependencyDemoService>();

// Scope validation for development
if (builder.Environment.IsDevelopment())
{
    builder.Host.UseDefaultServiceProvider(options =>
    {
        options.ValidateScopes = true;
        options.ValidateOnBuild = true;
    });
}

var app = builder.Build();

// Minimal API endpoint using scoped service
app.MapGet("/api/inventory/{sku}", async (
    string sku,
    string warehouseCode,
    IInventoryService inventoryService) =>
{
    var quantity = await inventoryService.GetStockQuantityAsync(sku, warehouseCode);
    return Results.Ok(new { Sku = sku, WarehouseCode = warehouseCode, Quantity = quantity });
});

app.Run();

// Service abstractions
public interface IInventoryService
{
    Task<int> GetStockQuantityAsync(string sku, string warehouseCode);
    Task<bool> IsAvailableAsync(string sku, string warehouseCode, int quantity);
}

public interface IWarehouseRepository
{
    Task<int> GetOnHandQuantityAsync(string sku, string warehouseCode);
    Task UpdateStockAsync(string sku, string warehouseCode, int quantity);
}

public interface IStockAlertService
{
    Task SendAlertAsync(string message);
}

// Repository implementation (Singleton)
public class InMemoryWarehouseRepository : IWarehouseRepository
{
    private readonly Dictionary<string, int> _stock = new();
    private readonly object _lock = new();

    public Task<int> GetOnHandQuantityAsync(string sku, string warehouseCode)
    {
        var key = $"{sku}:{warehouseCode}";
        lock (_lock)
        {
            return Task.FromResult(_stock.TryGetValue(key, out var qty) ? qty : 0);
        }
    }

    public Task UpdateStockAsync(string sku, string warehouseCode, int quantity)
    {
        var key = $"{sku}:{warehouseCode}";
        lock (_lock)
        {
            _stock[key] = quantity;
        }
        return Task.CompletedTask;
    }
}

// Service implementation (Scoped)
public class InventoryService : IInventoryService
{
    private readonly IWarehouseRepository _repository;

    public InventoryService(IWarehouseRepository repository)
    {
        _repository = repository;
    }

    public Task<int> GetStockQuantityAsync(string sku, string warehouseCode)
    {
        return _repository.GetOnHandQuantityAsync(sku, warehouseCode);
    }

    public async Task<bool> IsAvailableAsync(string sku, string warehouseCode, int quantity)
    {
        var onHand = await _repository.GetOnHandQuantityAsync(sku, warehouseCode);
        return onHand >= quantity;
    }
}

// Anti-pattern demonstration (do not use)
public class CaptiveDependencyDemoService
{
    private readonly IInventoryService _inventoryService;

    public CaptiveDependencyDemoService(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    public Task<int> CheckStockAsync(string sku, string warehouseCode)
    {
        return _inventoryService.GetStockQuantityAsync(sku, warehouseCode);
    }
}

// Corrected service (Singleton)
public class FixedWarehouseService
{
    private readonly IWarehouseRepository _repository;

    public FixedWarehouseService(IWarehouseRepository repository)
    {
        _repository = repository;
    }

    public Task<int> QueryStockAsync(string sku, string warehouseCode)
    {
        return _repository.GetOnHandQuantityAsync(sku, warehouseCode);
    }
}

// Disposable service with factory registration
public class StockAlertService : IStockAlertService, IDisposable
{
    private readonly HttpClient _httpClient;
    private bool _disposed;

    public StockAlertService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task SendAlertAsync(string message)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(StockAlertService));
        using var response = await _httpClient.PostAsJsonAsync("/alerts", new { Message = message });
        response.EnsureSuccessStatusCode();
    }

    public void Dispose()
    {
        _disposed = true;
        _httpClient?.Dispose();
    }
}
