using System.Diagnostics;

public class LoggingOrderServiceDecorator : IOrderService
{
    private readonly IOrderService _inner;
    private readonly ILogger<LoggingOrderServiceDecorator> _logger;

    public LoggingOrderServiceDecorator(
        IOrderService inner,
        ILogger<LoggingOrderServiceDecorator> logger)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<OrderResult> CreateOrderAsync(
        Guid customerId,
        IEnumerable<OrderItemDto> items,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Creating order for customer {CustomerId} with {ItemCount} items",
            customerId,
            items.Count());

        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = await _inner.CreateOrderAsync(customerId, items, cancellationToken);

            _logger.LogInformation(
                "Order {OrderId} created successfully in {ElapsedMs}ms",
                result.OrderId,
                stopwatch.ElapsedMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to create order for customer {CustomerId} after {ElapsedMs}ms",
                customerId,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    // Delegate other methods to _inner with similar logging...
    public Task<Order?> GetOrderByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => _inner.GetOrderByIdAsync(orderId, cancellationToken);

    public Task<bool> CancelOrderAsync(Guid orderId, string reason, CancellationToken cancellationToken = default)
        => _inner.CancelOrderAsync(orderId, reason, cancellationToken);
}
