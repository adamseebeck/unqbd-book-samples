public class FulfillmentProcessorBackgroundService : BackgroundService
{
    private readonly IFulfillmentJobQueue _jobQueue;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FulfillmentProcessorBackgroundService> _logger;

    public FulfillmentProcessorBackgroundService(
        IFulfillmentJobQueue jobQueue,
        IServiceProvider serviceProvider,
        ILogger<FulfillmentProcessorBackgroundService> logger)
    {
        _jobQueue = jobQueue;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var job = await _jobQueue.DequeueAsync(stoppingToken);

            using var _ = _logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = job.CorrelationId });

            // No stopping token here, so the current job can finish during shutdown
            await ProcessJobWithRetriesAsync(job, CancellationToken.None);
        }
    }

    private async Task ProcessJobWithRetriesAsync(FulfillmentJob job, CancellationToken cancellationToken)
    {
        const int maxRetries = 3;
        ShipmentConfirmation? confirmation = null;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await using var scope = _serviceProvider.CreateAsyncScope();
                var externalService = scope.ServiceProvider.GetRequiredService<IExternalShipmentService>();
                var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();

                if (await orderService.GetOrderStatusAsync(job.OrderId, cancellationToken) == OrderStatus.Shipped)
                {
                    _logger.LogInformation("Order {OrderId} already shipped", job.OrderId);
                    return;
                }

                // Keep the confirmation, so a retry does not create a second shipment
                confirmation ??= await externalService.CreateShipmentAsync(job.OrderId, job.TargetWarehouseCode, cancellationToken);
                await orderService.MarkAsShippedAsync(job.OrderId, confirmation.TrackingNumber, cancellationToken);

                _logger.LogInformation("Completed fulfillment for order {OrderId}", job.OrderId);
                return;
            }
            catch (Exception ex) when (attempt < maxRetries)
            {
                _logger.LogWarning(ex, "Attempt {Attempt} failed for order {OrderId}, retrying", attempt, job.OrderId);
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken);
            }
            catch (Exception ex)
            {
                // A shipment ID here means that the provider has the shipment but the order was not updated
                _logger.LogCritical(ex, "Order {OrderId} failed after {MaxRetries} attempts. Shipment: {ShipmentId}",
                    job.OrderId, maxRetries, confirmation?.ShipmentId ?? "none");
            }
        }
    }
}
