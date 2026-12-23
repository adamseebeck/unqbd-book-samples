[Collection("Database")]
public class SecureEndpointsTests
{
    private readonly HttpClient _client;
    private readonly DatabaseFixture _fixture;

    public SecureEndpointsTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Client;
    }

    [Fact]
    public async Task GetAdminData_AuthenticatedUser_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/api/admin/data");

        // Assert
        response.EnsureSuccessStatusCode();
    }
}
