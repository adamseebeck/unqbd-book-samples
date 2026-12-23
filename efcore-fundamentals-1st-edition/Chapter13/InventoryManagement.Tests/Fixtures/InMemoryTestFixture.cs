using InventoryManagement.Data;
using Microsoft.EntityFrameworkCore;

public class InMemoryTestFixture
{
    public InventoryDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new InventoryDbContext(options);
    }
}
