using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

public static class HealthCheckResponseWriter
{
    public static async Task WriteResponseAsync(
        HttpContext context,
        HealthReport report)
    {
        context.Response.ContentType = "application/problem+json";

        var statusCode = report.Status == HealthStatus.Unhealthy ? 503 : 200;
        context.Response.StatusCode = statusCode;

        var problemDetails = new
        {
            type = statusCode == 200
                ? "https://tools.ietf.org/html/rfc7231#section-6.3.1"
                : "https://tools.ietf.org/html/rfc7231#section-6.6.4",
            title = "Health Check Status",
            status = statusCode,
            instance = context.Request.Path.Value,
            overallStatus = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration
            })
        };

        await JsonSerializer.SerializeAsync(
            context.Response.Body,
            problemDetails,
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            },
            cancellationToken: default);
    }
}
