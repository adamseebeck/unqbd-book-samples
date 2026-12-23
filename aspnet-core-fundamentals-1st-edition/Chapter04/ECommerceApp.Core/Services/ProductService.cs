using ECommerceApp.Core.DTOs;
using ECommerceApp.Core.Interfaces;

namespace ECommerceApp.Core.Services;

public class ProductService : IProductService
{
    private static readonly List<ProductDto> Products =
    [
        new(1, "Laptop", "electronics", 1299.00m),
        new(2, "Running Shoes", "sports", 89.95m),
        new(3, "Garden Chair", "garden", 45.50m)
    ];

    public Task<IReadOnlyList<ProductDto>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<ProductDto>>(Products);

    public Task<ProductDto?> GetByIdAsync(int id) =>
        Task.FromResult(Products.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<ProductDto>> GetByCategoryAsync(string category) =>
        Task.FromResult<IReadOnlyList<ProductDto>>(Products
            .Where(p => p.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .ToList());
}
