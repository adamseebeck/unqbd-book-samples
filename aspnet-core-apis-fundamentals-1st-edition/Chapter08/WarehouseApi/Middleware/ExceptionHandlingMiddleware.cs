using System.Net;
using System.Text.Json;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ICorrelationContext correlationContext)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (ex is not BadHttpRequestException)
        {
            _logger.LogError(ex,
                "Unhandled exception occurred processing request {CorrelationId}",
                correlationContext.CorrelationId);

            await HandleExceptionAsync(context, correlationContext.CorrelationId);
        }
    }

    private static Task HandleExceptionAsync(
        HttpContext context,
        string correlationId)
    {
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var response = new ErrorResponse(
            Type: "https://api.warehouse.com/errors/internal-server-error",
            Title: "Internal Server Error",
            Status: context.Response.StatusCode,
            Detail: "An unexpected error occurred processing your request.",
            Instance: context.Request.Path,
            CorrelationId: correlationId
        );

        return context.Response.WriteAsJsonAsync(
            response,
            options: null,
            contentType: "application/problem+json");
    }
}
