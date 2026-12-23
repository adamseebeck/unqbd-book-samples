using Polly;

public record PaymentRequest(string OrderNumber, decimal Amount);
public record PaymentResult(string PaymentId, string Status);

public class PaymentGatewayService
{
    private readonly HttpClient _httpClient;
    private readonly ResiliencePipeline<HttpResponseMessage> _pipeline;

    public PaymentGatewayService(
        HttpClient httpClient,
        [FromKeyedServices("payment-api")] ResiliencePipeline<HttpResponseMessage> pipeline)
    {
        _httpClient = httpClient;
        _pipeline = pipeline;
    }

    public async Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request)
    {
        var response = await _pipeline.ExecuteAsync(
            async token => await _httpClient.PostAsJsonAsync("/api/payments", request, token),
            CancellationToken.None);

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PaymentResult>())!;
    }
}
