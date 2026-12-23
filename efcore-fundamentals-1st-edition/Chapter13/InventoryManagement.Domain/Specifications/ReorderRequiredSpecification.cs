using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Domain.Specifications;

public class ReorderRequiredSpecification : BaseSpecification<Product>
{
    public ReorderRequiredSpecification()
    {
        Criteria = p => p.StockQuantity <= p.ReorderPoint && p.IsActive;
        AddInclude(p => p.Supplier!);
        AddInclude("Supplier.Address");
        ApplyOrderByDescending(p => p.ReorderPoint - p.StockQuantity);
    }
}
