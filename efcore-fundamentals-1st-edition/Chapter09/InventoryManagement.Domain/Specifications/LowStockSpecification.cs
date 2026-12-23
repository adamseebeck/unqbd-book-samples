using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Domain.Specifications;

public class LowStockSpecification : BaseSpecification<Product>
{
    public LowStockSpecification(int threshold)
    {
        Criteria = p => p.StockQuantity <= threshold && p.IsActive;
        AddInclude(p => p.Category);
        ApplyOrderBy(p => p.StockQuantity);
    }
}
