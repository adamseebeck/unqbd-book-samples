using InventoryManagement.Data;
using Microsoft.EntityFrameworkCore.Storage;

public class IntegrationTestBase : IClassFixture<SqlServerTestFixture>, IAsyncLifetime
{
    protected readonly SqlServerTestFixture _fixture;
    private IDbContextTransaction _transaction = null!;
    protected InventoryDbContext Context { get; private set; } = null!;

    public IntegrationTestBase(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        Context = _fixture.CreateContext();
        _transaction = await Context.Database.BeginTransactionAsync();
    }

    public async Task DisposeAsync()
    {
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        await Context.DisposeAsync();
    }
}
