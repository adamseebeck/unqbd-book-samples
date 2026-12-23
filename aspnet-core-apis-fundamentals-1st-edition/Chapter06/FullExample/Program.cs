using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IdempotencyContext>();
builder.Services.AddSingleton<IInventoryService, InventoryService>();

var app = builder.Build();
app.MapStockEndpoints();
app.Run();

// Idempotency Support
public class IdempotencyContext
{
    private readonly ConcurrentDictionary<string, IdempotencyEntry> _entries = new();
    private readonly TimeSpan _expiration = TimeSpan.FromHours(24);

    public bool TryGetEntry(string key, out IdempotencyEntry? entry)
    {
        if (_entries.TryGetValue(key, out entry))
        {
            if (DateTime.UtcNow - entry.Timestamp > _expiration)
            {
                _entries.TryRemove(key, out _);
                entry = null;
                return false;
            }
            return true;
        }
        return false;
    }

    public void Store(string key, object response, int statusCode, string requestHash)
    {
        _entries.TryAdd(key, new IdempotencyEntry(response, statusCode, requestHash, DateTime.UtcNow));
    }

    public string CreateRequestHash(string warehouseCode, string productSku, int quantityChange, string reasonCode)
    {
        var input = $"{warehouseCode}|{productSku}|{quantityChange}|{reasonCode}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToBase64String(bytes);
    }

    public bool ValidateRequestHash(IdempotencyEntry entry, string warehouseCode, string productSku, int quantityChange, string reasonCode)
    {
        var currentHash = CreateRequestHash(warehouseCode, productSku, quantityChange, reasonCode);
        return entry.RequestHash == currentHash;
    }
}

public record IdempotencyEntry(object Response, int StatusCode, string RequestHash, DateTime Timestamp);

// Contracts
public record PaginationParameters(int PageNumber = 1, int PageSize = 10)
{
    public int Skip => (PageNumber - 1) * PageSize;
    public int Take => PageSize;
    public bool IsValid => PageNumber is > 0 and <= 100000 && PageSize is > 0 and <= 100;
}

public record StockFilterParameters(
    string? WarehouseCode = null,
    string? ProductSku = null,
    int? MinQuantity = null,
    int? MaxQuantity = null,
    string? SortBy = "ProductSku",
    bool SortDescending = false);

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

public record StockItemResponse(string ProductSku, string WarehouseCode, int OnHand, int Reserved, int Available, int ReorderThreshold);
public record ProductResponse(string Sku, string Name, string? Description, decimal UnitPrice, bool IsActive);

// Request Contracts
public record StockAdjustmentRequest(int QuantityChange, string ReasonCode);
public record UpdateStockRequest(int OnHand, int Reserved, int ReorderThreshold);
public record ProductSearchRequest(string? SearchTerm, int PageNumber = 1, int PageSize = 10);

// Result Contracts
public record StockAdjustmentResult(bool Success, StockItemResponse? StockItem, string? ErrorMessage, bool WasDuplicate = false, int StatusCode = 200);

// Service Interface
public interface IInventoryService
{
    Task<PagedResult<StockItemResponse>> GetStockAsync(PaginationParameters pagination, StockFilterParameters filters, CancellationToken ct = default);
    Task<StockItemResponse?> GetStockItemAsync(string warehouseCode, string productSku, CancellationToken ct = default);
    Task<StockAdjustmentResult> AdjustStockAsync(string warehouseCode, string productSku, int quantityChange, string reasonCode, string idempotencyKey, CancellationToken ct = default);
    Task<bool> UpdateStockAsync(string warehouseCode, string productSku, int onHand, int reserved, int reorderThreshold, CancellationToken ct = default);
    Task<bool> DeleteStockAsync(string warehouseCode, string productSku, CancellationToken ct = default);
    Task<PagedResult<ProductResponse>> SearchProductsAsync(string? searchTerm, PaginationParameters pagination, CancellationToken ct = default);
}

// Service Implementation
public class InventoryService : IInventoryService
{
    private readonly IdempotencyContext _idempotencyContext;
    private readonly ConcurrentDictionary<string, StockItem> _stock = new();
    private readonly List<Product> _products = new();
    private readonly object _stockLock = new();

    public InventoryService(IdempotencyContext idempotencyContext)
    {
        _idempotencyContext = idempotencyContext;
        _stock.TryAdd("WH001-SKU1234", new StockItem("SKU1234", "WH001", 100, 10, 20));
        _stock.TryAdd("WH001-SKU5678", new StockItem("SKU5678", "WH001", 50, 5, 10));
        _products.Add(new Product("SKU1234", "Widget A", "Standard widget", 19.99m, true));
        _products.Add(new Product("SKU5678", "Widget B", "Premium widget", 29.99m, true));
    }

    public Task<PagedResult<StockItemResponse>> GetStockAsync(PaginationParameters pagination, StockFilterParameters filters, CancellationToken ct)
    {
        var query = _stock.Values.AsEnumerable();

        if (!string.IsNullOrEmpty(filters.WarehouseCode))
            query = query.Where(s => s.WarehouseCode == filters.WarehouseCode);
        if (!string.IsNullOrEmpty(filters.ProductSku))
            query = query.Where(s => s.ProductSku == filters.ProductSku);
        if (filters.MinQuantity.HasValue)
            query = query.Where(s => s.OnHand >= filters.MinQuantity.Value);
        if (filters.MaxQuantity.HasValue)
            query = query.Where(s => s.OnHand <= filters.MaxQuantity.Value);

        query = filters.SortBy?.ToLowerInvariant() switch
        {
            "onhand" => filters.SortDescending
                ? query.OrderByDescending(s => s.OnHand)
                : query.OrderBy(s => s.OnHand),
            "available" => filters.SortDescending
                ? query.OrderByDescending(s => s.OnHand - s.Reserved)
                : query.OrderBy(s => s.OnHand - s.Reserved),
            _ => filters.SortDescending
                ? query.OrderByDescending(s => s.ProductSku)
                : query.OrderBy(s => s.ProductSku)
        };

        var totalCount = query.Count();

        var items = query
            .Skip(pagination.Skip)
            .Take(pagination.Take)
            .Select(s => new StockItemResponse(s.ProductSku, s.WarehouseCode, s.OnHand, s.Reserved, s.OnHand - s.Reserved, s.ReorderThreshold))
            .ToList();

        return Task.FromResult(new PagedResult<StockItemResponse>(items, totalCount, pagination.PageNumber, pagination.PageSize));
    }

    public Task<StockItemResponse?> GetStockItemAsync(string warehouseCode, string productSku, CancellationToken ct)
    {
        var key = $"{warehouseCode}-{productSku}";
        if (_stock.TryGetValue(key, out var item))
            return Task.FromResult<StockItemResponse?>(new StockItemResponse(item.ProductSku, item.WarehouseCode, item.OnHand, item.Reserved, item.OnHand - item.Reserved, item.ReorderThreshold));
        return Task.FromResult<StockItemResponse?>(null);
    }

    public Task<StockAdjustmentResult> AdjustStockAsync(string warehouseCode, string productSku, int quantityChange, string reasonCode, string idempotencyKey, CancellationToken ct)
    {
        lock (_stockLock)
        {
            var requestHash = _idempotencyContext.CreateRequestHash(warehouseCode, productSku, quantityChange, reasonCode);

            if (_idempotencyContext.TryGetEntry(idempotencyKey, out var entry)
                && entry is not null)
            {
                if (!_idempotencyContext.ValidateRequestHash(entry, warehouseCode, productSku, quantityChange, reasonCode))
                    return Task.FromResult(new StockAdjustmentResult(false, null, "Idempotency key reused with different payload", false, 409));
                return Task.FromResult(new StockAdjustmentResult(true, (StockItemResponse?)entry.Response, null, true, entry.StatusCode));
            }

            var key = $"{warehouseCode}-{productSku}";
            if (!_stock.TryGetValue(key, out var item))
                return Task.FromResult(new StockAdjustmentResult(false, null, "Stock item not found", false, 404));

            if (item.OnHand + quantityChange < item.Reserved)
                return Task.FromResult(new StockAdjustmentResult(false, null, "Insufficient stock", false, 409));

            var updated = item with { OnHand = item.OnHand + quantityChange };
            _stock[key] = updated;

            var response = new StockItemResponse(updated.ProductSku, updated.WarehouseCode, updated.OnHand, updated.Reserved, updated.OnHand - updated.Reserved, updated.ReorderThreshold);
            _idempotencyContext.Store(idempotencyKey, response, 201, requestHash);

            return Task.FromResult(new StockAdjustmentResult(true, response, null, false, 201));
        }
    }

    public Task<bool> UpdateStockAsync(string warehouseCode, string productSku, int onHand, int reserved, int reorderThreshold, CancellationToken ct)
    {
        lock (_stockLock)
        {
            var key = $"{warehouseCode}-{productSku}";
            if (!_stock.ContainsKey(key)) return Task.FromResult(false);
            _stock[key] = new StockItem(productSku, warehouseCode, onHand, reserved, reorderThreshold);
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteStockAsync(string warehouseCode, string productSku, CancellationToken ct)
    {
        lock (_stockLock)
        {
            return Task.FromResult(_stock.TryRemove($"{warehouseCode}-{productSku}", out _));
        }
    }

    public Task<PagedResult<ProductResponse>> SearchProductsAsync(string? searchTerm, PaginationParameters pagination, CancellationToken ct)
    {
        var query = _products.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(p => p.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) || p.Sku.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));

        var totalCount = query.Count();
        var items = query.Skip(pagination.Skip).Take(pagination.Take)
            .Select(p => new ProductResponse(p.Sku, p.Name, p.Description, p.UnitPrice, p.IsActive))
            .ToList();

        return Task.FromResult(new PagedResult<ProductResponse>(items, totalCount, pagination.PageNumber, pagination.PageSize));
    }

    private record StockItem(string ProductSku, string WarehouseCode, int OnHand, int Reserved, int ReorderThreshold);
    private record Product(string Sku, string Name, string? Description, decimal UnitPrice, bool IsActive);
}

// Endpoints
public static class StockEndpoints
{
    public static IEndpointRouteBuilder MapStockEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/warehouses/{warehouseCode}/stock").WithTags("Stock");

        group.MapGet("/", async (string warehouseCode, [AsParameters] PaginationParameters pagination, [AsParameters] StockFilterParameters filters, IInventoryService service, CancellationToken ct) =>
        {
            if (!pagination.IsValid) return Results.BadRequest(new { Error = "Invalid pagination" });
            var result = await service.GetStockAsync(pagination, filters with { WarehouseCode = warehouseCode }, ct);
            return Results.Ok(result);
        });

        group.MapGet("/{productSku}", async (string warehouseCode, string productSku, IInventoryService service, CancellationToken ct) =>
        {
            var item = await service.GetStockItemAsync(warehouseCode, productSku, ct);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        group.MapPost("/{productSku}/adjustments", async (string warehouseCode, string productSku, StockAdjustmentRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, IInventoryService service, CancellationToken ct) =>
        {
            if (string.IsNullOrEmpty(idempotencyKey)) return Results.BadRequest(new { Error = "Idempotency-Key required" });

            var validReasons = new[] { "CORRECTION", "RECEIPT", "DAMAGE", "RETURN" };
            if (!validReasons.Contains(request.ReasonCode))
                return Results.UnprocessableEntity(new { Error = "Invalid reason code" });

            var result = await service.AdjustStockAsync(warehouseCode, productSku, request.QuantityChange, request.ReasonCode, idempotencyKey, ct);

            if (!result.Success)
                return result.StatusCode == 404 ? Results.NotFound() : Results.Conflict(new { Error = result.ErrorMessage });

            return result.WasDuplicate ? Results.Ok(result.StockItem) : Results.Created($"/api/warehouses/{warehouseCode}/stock/{productSku}", result.StockItem);
        });

        group.MapPut("/{productSku}", async (string warehouseCode, string productSku, UpdateStockRequest request, IInventoryService service, CancellationToken ct) =>
        {
            if (request.Reserved < 0 || request.OnHand < request.Reserved || request.ReorderThreshold < 0)
                return Results.BadRequest(new { Error = "Quantities must not be negative, and OnHand must cover Reserved" });

            var updated = await service.UpdateStockAsync(warehouseCode, productSku, request.OnHand, request.Reserved, request.ReorderThreshold, ct);
            return updated ? Results.NoContent() : Results.NotFound();
        });

        group.MapDelete("/{productSku}", async (string warehouseCode, string productSku, IInventoryService service, CancellationToken ct) =>
        {
            var deleted = await service.DeleteStockAsync(warehouseCode, productSku, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        });

        app.MapGet("/api/products", async ([AsParameters] ProductSearchRequest request, IInventoryService service, CancellationToken ct) =>
        {
            var pagination = new PaginationParameters(request.PageNumber, request.PageSize);
            if (!pagination.IsValid) return Results.BadRequest(new { Error = "Invalid pagination" });
            var result = await service.SearchProductsAsync(request.SearchTerm, pagination, ct);
            return Results.Ok(result);
        }).WithTags("Products");

        return app;
    }
}
