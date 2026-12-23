using ECommerceApp.Core.DTOs;

namespace ECommerceApp.Core.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetAllAsync();
    Task<ProductDto?> GetByIdAsync(int id);
    Task<IReadOnlyList<ProductDto>> GetByCategoryAsync(string category);
}
