public class DatabaseFixture : IAsyncLifetime
{
    private const string TestDatabase = "AdventureWorks_IntegrationTest";
    private readonly AdventureWorksWebApplicationFactory _factory;
    private Respawner _respawner;
    private string _connectionString;
    public HttpClient Client { get; private set; }
    public IServiceProvider Services => _factory.Services;
    public AdventureWorksWebApplicationFactory Factory => _factory;

    public DatabaseFixture()
    {
        _factory = new AdventureWorksWebApplicationFactory();
        Client = _factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider
            .GetRequiredService<AdventureWorksDbContext>();

        _connectionString = context.Database.GetConnectionString();
        using var conn = CreateTestConnection();

        await context.Database.MigrateAsync();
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
