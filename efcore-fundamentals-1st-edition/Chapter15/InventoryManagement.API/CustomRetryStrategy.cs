using Microsoft.EntityFrameworkCore;

public class CustomRetryStrategy : SqlServerRetryingExecutionStrategy
{
    public CustomRetryStrategy(
        DbContext context,
        int maxRetryCount,
        TimeSpan maxRetryDelay,
        ICollection<int>? errorNumbersToAdd)
        : base(context, maxRetryCount, maxRetryDelay, errorNumbersToAdd)
    {
    }

    protected override TimeSpan? GetNextDelay(Exception lastException)
    {
        var delay = base.GetNextDelay(lastException);
        Console.WriteLine(delay is null
            ? $"Transient failure, no retries left: {lastException.Message}"
            : $"Transient failure, retrying in {delay}: {lastException.Message}");
        return delay;
    }
}
