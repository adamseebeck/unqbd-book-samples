namespace WarehouseApi.Services;

public interface IProductService
{
    Task<ProductDetail?> GetBySkuAsync(string sku);
}
