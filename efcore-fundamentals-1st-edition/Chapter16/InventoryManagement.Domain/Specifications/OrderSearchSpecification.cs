using Ardalis.Specification;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Domain.Specifications;

public class OrderSearchSpecification : Specification<Order>
{
    public OrderSearchSpecification(
        int? customerId = null,
        OrderStatus? status = null,
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        if (customerId.HasValue)
        {
            Query.Where(o => o.CustomerId == customerId.Value);
        }

        if (status.HasValue)
        {
            Query.Where(o => o.Status == status.Value);
        }

        if (startDate.HasValue)
        {
            Query.Where(o => o.OrderDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            // Include the whole end day
            Query.Where(o => o.OrderDate.Date <= endDate.Value.Date);
        }

        Query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);
    }
}
