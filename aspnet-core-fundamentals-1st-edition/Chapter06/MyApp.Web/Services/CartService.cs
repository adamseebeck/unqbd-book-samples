namespace MyApp.Web.Services;

public interface ICartService
{
    Task<int> GetItemCountAsync(string? userId);
}

public class CartService : ICartService
{
    // Stands in for a real cart
    public Task<int> GetItemCountAsync(string? userId) => Task.FromResult(0);
}
