[Collection("Database")]
public class MiddlewareAndFilterTests
{
    [Fact]
    public async Task CorrelationIdMiddleware_AddsHeaderToResponse()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/health");

        // Assert
        Assert.True(response.Headers.Contains("X-Correlation-ID"));
    }

    [Fact]
    public async Task ValidationFilter_InvalidModel_ReturnsBadRequest()
    {
        // Arrange
        var filter = new ValidationFilter<CreateOrderRequest>();
        var invalidRequest = new CreateOrderRequest { CustomerId = -1 };

        var context = new DefaultEndpointFilterInvocationContext(
            new DefaultHttpContext(),
            invalidRequest);

        var next = new EndpointFilterDelegate(
            _ => new ValueTask<object>(Results.Ok()));

        // Act
        var result = await filter.InvokeAsync(context, next);

        // Assert
        var problem = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
    }
}
