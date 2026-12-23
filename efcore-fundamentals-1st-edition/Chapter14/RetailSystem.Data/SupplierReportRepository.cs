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
                    s.Id AS SupplierId,
                    s.Name AS SupplierName,
                    COUNT(DISTINCT o.Id) AS TotalOrders,
                    SUM(oi.Quantity * oi.UnitPrice) AS TotalRevenue,
                    AVG(CAST(DATEDIFF(day, o.OrderDate, o.ShippedDate) AS float))
                        AS AverageFulfillmentDays
                FROM Suppliers s
                JOIN Products p ON p.SupplierId = s.Id
                JOIN OrderItems oi ON oi.ProductId = p.Id
                JOIN Orders o ON o.Id = oi.OrderId
                WHERE o.OrderDate >= {startDate}
                  AND o.OrderDate <= {endDate}
                  AND o.Status = 'Delivered'
                  AND o.ShippedDate IS NOT NULL
                  AND o.IsDeleted = 0 -- query filters do not apply inside raw SQL
                GROUP BY s.Id, s.Name
                HAVING COUNT(DISTINCT o.Id) > 5")
            .ToListAsync();

        return reports;
    }
}
