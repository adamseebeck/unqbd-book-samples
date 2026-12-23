using Microsoft.Data.SqlClient;
using RetailInventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace RetailInventory.Data;

public class ProductQueries
{
    private readonly string _connectionString;
    private readonly RetailDbContext _context;

    public ProductQueries(string connectionString, RetailDbContext context)
    {
        _connectionString = connectionString;
        _context = context;
    }

    public List<Product> GetLowStockProducts(int categoryId, int threshold)
    {
        var products = new List<Product>();

        using var connection = new SqlConnection(_connectionString);
        connection.Open();

        using var command = new SqlCommand(
            "SELECT p.ProductId, p.Name, p.Sku, p.StockQuantity, " +
            "c.CategoryId, c.Name AS CategoryName " +
            "FROM Products p " +
            "INNER JOIN Categories c ON p.CategoryId = c.CategoryId " +
            "WHERE p.CategoryId = @categoryId AND p.StockQuantity < @threshold",
            connection);

        command.Parameters.Add(new SqlParameter("@categoryId", categoryId));
        command.Parameters.Add(new SqlParameter("@threshold", threshold));

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var product = new Product
            {
                ProductId = reader.GetInt32(0),
                Name = reader.GetString(1),
                Sku = reader.GetString(2),
                StockQuantity = reader.GetInt32(3),
                CategoryId = reader.GetInt32(4),
                Category = new Category
                {
                    CategoryId = reader.GetInt32(4),
                    Name = reader.GetString(5)
                }
            };
            products.Add(product);
        }

        return products;
    }

    public async Task<List<Product>> GetLowStockProductsAsync(
        int categoryId,
        int threshold)
    {
        return await _context.Products
            .Include(p => p.Category)
            .Where(p => p.CategoryId == categoryId &&
                        p.StockQuantity < threshold)
            .ToListAsync();
    }
}
