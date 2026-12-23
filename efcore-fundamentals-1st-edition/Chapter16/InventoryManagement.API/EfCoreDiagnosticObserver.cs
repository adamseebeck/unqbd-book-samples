// EfCoreDiagnosticObserver.cs
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace InventoryManagement.API;

public class EfCoreDiagnosticObserver : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
{
    private readonly ILogger<EfCoreDiagnosticObserver> _logger;
    private readonly List<IDisposable> _subscriptions = new();

    public EfCoreDiagnosticObserver(ILogger<EfCoreDiagnosticObserver> logger)
    {
        _logger = logger;
    }

    public void OnNext(DiagnosticListener listener)
    {
        if (listener.Name == "Microsoft.EntityFrameworkCore")
        {
            _subscriptions.Add(listener.Subscribe(this));
        }
    }

    public void OnNext(KeyValuePair<string, object?> value)
    {
        if (value.Key == "Microsoft.EntityFrameworkCore.Database.Command.CommandExecuted")
        {
            var data = value.Value as CommandExecutedEventData;
            if (data?.Duration > TimeSpan.FromMilliseconds(500))
            {
                _logger.LogWarning(
                    "Slow query detected: {Duration}ms. Command: {Command}",
                    data.Duration.TotalMilliseconds,
                    data.Command.CommandText);
            }
        }
    }

    public void OnCompleted() { }
    public void OnError(Exception error) { }

    public void Dispose()
    {
        _subscriptions.ForEach(s => s.Dispose());
    }
}
