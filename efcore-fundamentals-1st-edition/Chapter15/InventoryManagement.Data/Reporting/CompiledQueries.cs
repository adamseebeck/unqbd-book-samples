using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Data.Reporting;

public static class CompiledQueries
{
    private static readonly Func<InventoryDbContext, string, Task<Product?>>
        GetProductBySku =
            EF.CompileAsyncQuery(
                (InventoryDbContext context, string sku) =>
                    context.Products
                        .AsNoTracking()
                        .FirstOrDefault(p => p.Sku == sku));

    private static readonly Func<InventoryDbContext, int, int,
        IAsyncEnumerable<Product>>
        GetProductsByCategory =
            EF.CompileAsyncQuery(
                (InventoryDbContext context, int categoryId, int pageSize) =>
                    context.Products
                        .AsNoTracking()
                        .Where(p => p.CategoryId == categoryId)
                        .OrderBy(p => p.Name)
                        .Take(pageSize));

    public static Task<Product?> GetProductBySkuAsync(
        InventoryDbContext context,
        string sku)
    {
        return GetProductBySku(context, sku);
    }

    public static IAsyncEnumerable<Product> GetProductsByCategoryAsync(
        InventoryDbContext context,
        int categoryId,
        int pageSize)
    {
        return GetProductsByCategory(context, categoryId, pageSize);
    }
}
