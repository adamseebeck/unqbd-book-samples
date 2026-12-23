public class TransactionFixture : IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private IServiceScope _scope;
    private IDbContextTransaction _transaction;
    public AdventureWorksDbContext Context { get; private set; }
    public HttpClient Client { get; private set; }

    public TransactionFixture()
    {
        _factory = new CustomWebApplicationFactory();
        Client = _factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        _scope = _factory.Services.CreateScope();
        Context = _scope.ServiceProvider.GetRequiredService<AdventureWorksDbContext>();
        _transaction = await Context.Database.BeginTransactionAsync();
    }

    public async Task DisposeAsync()
    {
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        _scope.Dispose();
        await _factory.DisposeAsync();
    }
}
