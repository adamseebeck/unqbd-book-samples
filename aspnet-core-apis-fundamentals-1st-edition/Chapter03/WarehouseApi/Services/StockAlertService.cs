public class StockAlertService : IStockAlertService, IDisposable
{
    private readonly HttpClient _httpClient;
    private bool _disposed;

    public StockAlertService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task SendAlertAsync(string message)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(StockAlertService));
        using var response = await _httpClient.PostAsJsonAsync("/alerts", new { Message = message });
        response.EnsureSuccessStatusCode();
    }

    public void Dispose()
    {
        _disposed = true;
        _httpClient?.Dispose();
    }
}
