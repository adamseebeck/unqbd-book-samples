public record ProductDto(int Id, string Name, decimal Price);

public record ProductDetailedDto(int Id, string Name, decimal Price, int StockLevel);

public interface IProductService
{
    Task<IEnumerable<ProductDto>> GetAllAsync();
    Task<IEnumerable<ProductDetailedDto>> GetAllDetailedAsync(CancellationToken ct);
}

// In-memory data keeps the example self-contained. Replace it with your own service from Chapter 11.
public class ProductService : IProductService
{
    private static readonly List<ProductDetailedDto> Products =
    [
        new(1, "Mechanical Keyboard", 129.99m, 42),
        new(2, "USB-C Dock", 89.50m, 7)
    ];

    public Task<IEnumerable<ProductDto>> GetAllAsync() =>
        Task.FromResult(Products.Select(p => new ProductDto(p.Id, p.Name, p.Price)));

    public Task<IEnumerable<ProductDetailedDto>> GetAllDetailedAsync(CancellationToken ct) =>
        Task.FromResult<IEnumerable<ProductDetailedDto>>(Products);
}
