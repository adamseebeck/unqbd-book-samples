using WarehouseApi.Contracts;

namespace WarehouseApi.Services;

public interface IProductService
{
    Task<ProductDto?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default);
    Task<PagedResult<ProductDto>> SearchAsync(ProductSearchRequest request, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateAsync(string sku, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task DeactivateAsync(string sku, CancellationToken cancellationToken = default);
}

public interface IInventoryService
{
    Task<StockItemDto?> GetStockAsync(string warehouseCode, string sku, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockItemDto>> GetStockByWarehouseAsync(string warehouseCode, CancellationToken cancellationToken = default);
    Task<StockAdjustmentDto> AdjustStockAsync(string warehouseCode, string sku, StockAdjustmentRequest request, CancellationToken cancellationToken = default);
    Task ReserveStockAsync(string warehouseCode, string sku, int quantity, CancellationToken cancellationToken = default);
}

public interface IOrderService
{
    Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<OrderDto> AllocateAsync(Guid orderId, string warehouseCode, CancellationToken cancellationToken = default);
    Task<OrderDto> FulfillAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid orderId, CancellationToken cancellationToken = default);
}
