using Polly;
using Polly.CircuitBreaker;
using Polly.Timeout;

public record StockLevel(int Quantity);

public interface IInventoryService
{
    Task<StockLevel?> GetStockAsync(int productId, CancellationToken ct = default);
}

public class InventoryService : IInventoryService
{
    private readonly HttpClient _httpClient;
    private readonly ResiliencePipeline<HttpResponseMessage> _pipeline;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        HttpClient httpClient,
        [FromKeyedServices("inventory-api")] ResiliencePipeline<HttpResponseMessage> pipeline,
        ILogger<InventoryService> logger)
    {
        _httpClient = httpClient;
        _pipeline = pipeline;
        _logger = logger;
    }

    public async Task<StockLevel?> GetStockAsync(int productId, CancellationToken ct = default)
    {
        try
        {
            using var response = await _pipeline.ExecuteAsync(
                async token => await _httpClient.GetAsync($"/stock/{productId}", token), ct);

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<StockLevel>(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException
            or BrokenCircuitException or TimeoutRejectedException)
        {
            // The catalog still works when the inventory service is down
            _logger.LogWarning(ex, "Stock level for product {ProductId} is unavailable", productId);
            return null;
        }
    }
}
