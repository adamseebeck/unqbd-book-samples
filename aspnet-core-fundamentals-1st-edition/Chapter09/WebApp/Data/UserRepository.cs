public interface IUserRepository
{
    Task<string[]> GetPermissionsAsync(string userId);
    Task<DateTime?> GetDateOfBirthAsync(string userId);
}

public class UserRepository : IUserRepository
{
    public Task<string[]> GetPermissionsAsync(string userId) =>
        Task.FromResult(userId == "alice" ? new[] { "documents.write" } : []);

    public Task<DateTime?> GetDateOfBirthAsync(string userId) =>
        Task.FromResult<DateTime?>(userId switch
        {
            "alice" => new DateTime(1990, 5, 1),
            "bob" => DateTime.Today.AddYears(-18),
            _ => null
        });
}
