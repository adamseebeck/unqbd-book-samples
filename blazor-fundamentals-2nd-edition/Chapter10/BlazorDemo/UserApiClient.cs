public class UserApiClient
{
    private readonly HttpClient _http;

    public UserApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<User[]> GetUsersAsync()
    {
        return await _http.GetFromJsonAsync<User[]>("users") ?? [];
    }
}
