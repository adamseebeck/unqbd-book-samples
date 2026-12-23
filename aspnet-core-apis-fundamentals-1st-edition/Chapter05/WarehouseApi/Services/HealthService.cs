using System.Collections.Concurrent;
using WarehouseApi.Contracts;

namespace WarehouseApi.Services;

public class HealthService : IHealthService
{
    public Task<HealthCheckResponse> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        var response = new HealthCheckResponse(
            Status: "Healthy",
            Timestamp: DateTime.UtcNow,
            Version: "1.0.0"
        );

        return Task.FromResult(response);
    }
}
