public class DatabaseFixture : IAsyncLifetime
{
    private const string TestDatabase = "AdventureWorks_Test";
    private readonly CustomWebApplicationFactory _factory;
    private Respawner _respawner;
    private string _connectionString;

    public DatabaseFixture()
    {
        _factory = new CustomWebApplicationFactory();
    }

    public HttpClient Client => _factory.CreateClient();
    public IServiceProvider Services => _factory.Services;

    public async Task InitializeAsync()
    {
        // Use the test connection that CustomWebApplicationFactory configured
        using var scope = _factory.Services.CreateScope();
        _connectionString = scope.ServiceProvider
            .GetRequiredService<AdventureWorksDbContext>()
            .Database.GetConnectionString();

        using var conn = CreateTestConnection();
        await conn.OpenAsync();

        _respawner = await Respawner.CreateAsync(conn, new RespawnerOptions
        {
            TablesToIgnore = new Table[] { "__EFMigrationsHistory" },
            WithReseed = true
        });
    }

    public async Task ResetStateAsync()
    {
        using var conn = CreateTestConnection();
        await conn.OpenAsync();
        await _respawner.ResetAsync(conn);
    }

    // A reset deletes every row, so refuse any database except the test one
    private SqlConnection CreateTestConnection()
    {
        var conn = new SqlConnection(_connectionString);
        if (conn.Database != TestDatabase)
        {
            throw new InvalidOperationException(
                $"Tests may only reset {TestDatabase}, not '{conn.Database}'.");
        }

        return conn;
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
    }
}
