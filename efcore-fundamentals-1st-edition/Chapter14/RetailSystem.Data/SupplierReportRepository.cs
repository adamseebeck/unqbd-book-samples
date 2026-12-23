using Microsoft.EntityFrameworkCore;
using RetailSystem.Domain;

namespace RetailSystem.Data;

public class SupplierReportRepository
{
    private readonly RetailSystemDbContext context;

    public SupplierReportRepository(RetailSystemDbContext context)
    {
        this.context = context;
    }

    public async Task<List<SupplierPerformanceReport>> GetSupplierPerformanceAsync(
        DateTime startDate,
        DateTime endDate)
    {
        // Note: DATEDIFF syntax below is SQL Server specific
        var reports = await context.SupplierPerformanceReports
            .FromSqlInterpolated($@"
                SELECT
                    SupplierId,
                    SupplierName,
                    COUNT(*) AS TotalOrders,
                    SUM(OrderRevenue) AS TotalRevenue,
                    AVG(FulfillmentDays) AS AverageFulfillmentDays
                FROM (
                    -- One row per supplier and order, so that an order with
                    -- many items counts only once in the average
                    SELECT
                        s.Id AS SupplierId,
                        s.Name AS SupplierName,
                        SUM(oi.Quantity * oi.UnitPrice) AS OrderRevenue,
                        CAST(DATEDIFF(day, o.OrderDate, o.ShippedDate) AS float)
                            AS FulfillmentDays
                    FROM Suppliers s
                    JOIN Products p ON p.SupplierId = s.Id
                    JOIN OrderItems oi ON oi.ProductId = p.Id
                    JOIN Orders o ON o.Id = oi.OrderId
                    WHERE o.OrderDate >= {startDate}
                      AND o.OrderDate <= {endDate}
                      AND o.Status = 'Delivered'
                      AND o.ShippedDate IS NOT NULL
                      AND o.IsDeleted = 0 -- query filters do not apply inside raw SQL
                    GROUP BY s.Id, s.Name, o.Id, o.OrderDate, o.ShippedDate
                ) AS supplierOrders
                GROUP BY SupplierId, SupplierName
                HAVING COUNT(*) > 5")
            .ToListAsync();

        return reports;
    }
}
