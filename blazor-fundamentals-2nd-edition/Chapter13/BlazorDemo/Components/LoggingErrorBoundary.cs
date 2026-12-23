using Microsoft.AspNetCore.Components.Web;

namespace BlazorDemo.Components;

public class LoggingErrorBoundary : ErrorBoundary
{
    protected override Task OnErrorAsync(Exception exception)
    {
        Console.WriteLine($"Error encountered: {exception.Message}");
        return base.OnErrorAsync(exception);
    }
}
