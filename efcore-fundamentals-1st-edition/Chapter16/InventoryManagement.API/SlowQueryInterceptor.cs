// SlowQueryInterceptor.cs
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace InventoryManagement.API;

public class SlowQueryInterceptor : DbCommandInterceptor
{
    private readonly ILogger<SlowQueryInterceptor> _logger;
    private readonly TimeSpan _threshold = TimeSpan.FromMilliseconds(500);

    public SlowQueryInterceptor(ILogger<SlowQueryInterceptor> logger)
    {
        _logger = logger;
    }

    public override async ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        LogIfSlow(command, eventData.Duration);

        return await base.ReaderExecutedAsync(
            command, eventData, result, cancellationToken);
    }

    // ExecuteUpdate, ExecuteDelete, and ExecuteSql come through here
    public override async ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        LogIfSlow(command, eventData.Duration);

        return await base.NonQueryExecutedAsync(
            command, eventData, result, cancellationToken);
    }

    private void LogIfSlow(DbCommand command, TimeSpan duration)
    {
        if (duration > _threshold)
        {
            _logger.LogWarning(
                "Slow query detected: {Duration}ms. SQL: {Sql}",
                duration.TotalMilliseconds,
                command.CommandText);

            // Add telemetry here for APM tools like Application Insights
        }
    }
}
