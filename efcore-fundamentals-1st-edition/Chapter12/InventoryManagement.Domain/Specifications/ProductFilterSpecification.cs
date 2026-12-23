using Ardalis.Specification;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Domain.Specifications;

public class ProductFilterSpecification : Specification<Product>
{
    public ProductFilterSpecification(
        int? categoryId = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? searchTerm = null)
    {
        Query.AsNoTracking();

        if (categoryId.HasValue)
        {
            Query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (minPrice.HasValue)
        {
            Query.Where(p => p.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            Query.Where(p => p.Price <= maxPrice.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            Query.Where(p => p.Name.Contains(searchTerm) ||
                           p.Description!.Contains(searchTerm));
        }

        Query.OrderBy(p => p.Name).ThenBy(p => p.Id);
    }
}
