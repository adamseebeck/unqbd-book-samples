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
        using var response = await _pipeline.ExecuteAsync(
            async token =>
            {
                using var message = new HttpRequestMessage(
                    HttpMethod.Post, "/api/payments")
                {
                    Content = JsonContent.Create(request)
                };
                // One key per order, so the provider takes only
                // one payment. Use the header name that your
                // provider documents.
                message.Headers.Add("Idempotency-Key", request.OrderNumber);
                return await _httpClient.SendAsync(message, token);
            },
            CancellationToken.None);

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PaymentResult>())!;
    }
}
