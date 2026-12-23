public record UserProfile(string? Name, DateTime LoadedAt);

public interface IUserService
{
    Task<UserProfile> GetProfileAsync(string? name);
}

// Stands in for a slow lookup. LoadedAt shows whether a response came from the cache.
public class UserService : IUserService
{
    public Task<UserProfile> GetProfileAsync(string? name)
        => Task.FromResult(new UserProfile(name, DateTime.UtcNow));
}
