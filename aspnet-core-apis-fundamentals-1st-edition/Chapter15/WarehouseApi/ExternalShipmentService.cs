public class ExternalShipmentService : IExternalShipmentService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ExternalShipmentService> _logger;

    public ExternalShipmentService(HttpClient httpClient, ILogger<ExternalShipmentService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ShipmentConfirmation> CreateShipmentAsync(
        Guid orderId,
        string warehouseCode,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/shipments")
        {
            Content = JsonContent.Create(new { OrderId = orderId, WarehouseCode = warehouseCode })
        };

        // The same key on every attempt tells the provider that this is one shipment
        request.Headers.Add("Idempotency-Key", orderId.ToString());

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ShipmentConfirmation>(cancellationToken: cancellationToken);

        return result ?? throw new InvalidOperationException("Null response from shipment service");
    }
}
