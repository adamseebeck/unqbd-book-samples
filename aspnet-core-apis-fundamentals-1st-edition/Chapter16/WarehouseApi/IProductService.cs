public interface IProductService
{
    Task<IEnumerable<ProductDto>> SearchAsync(string? searchTerm, CancellationToken ct);
}
