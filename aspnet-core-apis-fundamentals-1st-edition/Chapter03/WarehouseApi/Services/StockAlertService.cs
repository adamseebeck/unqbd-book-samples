public class StockAlertService : IStockAlertService, IDisposable
{
    private readonly HttpClient _httpClient;
    private bool _disposed;

    public StockAlertService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task SendAlertAsync(string message)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(StockAlertService));
        return _httpClient.PostAsJsonAsync("/alerts", new { Message = message });
    }

    public void Dispose()
    {
        _disposed = true;
        _httpClient?.Dispose();
    }
}
