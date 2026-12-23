using InventoryManagement.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public class SqliteTestFixture : IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteTestFixture()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public InventoryDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlite(_connection)
            .Options;

        return new SqliteInventoryDbContext(options);
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
    }
}
