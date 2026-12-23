public interface IUserService
{
    Task<string> GetTenantIdAsync(string? userId);
}

// Stands in for a lookup in your own tenant table
public class UserService : IUserService
{
    public Task<string> GetTenantIdAsync(string? userId) => Task.FromResult("tenant-1");
}
