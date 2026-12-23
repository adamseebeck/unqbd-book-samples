using Microsoft.Extensions.Diagnostics.HealthChecks;

public class BackgroundQueueHealthCheck : IHealthCheck
{
    private readonly IFulfillmentJobQueue _queue;
    private readonly int _threshold;

    public BackgroundQueueHealthCheck(
        IFulfillmentJobQueue queue,
        IConfiguration config)
    {
        _queue = queue;
        _threshold = config.GetValue<int>("HealthChecks:QueueThreshold", 1000);
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var count = _queue.Count;

        if (count > _threshold)
        {
            return Task.FromResult(HealthCheckResult.Degraded(
                $"Queue depth {count} exceeds threshold {_threshold}"));
        }

        return Task.FromResult(HealthCheckResult.Healthy(
            $"Queue depth: {count}"));
    }
}
