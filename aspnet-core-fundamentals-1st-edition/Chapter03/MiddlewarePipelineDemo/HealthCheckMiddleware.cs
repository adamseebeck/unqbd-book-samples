public class HealthCheckMiddleware : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // Does not call next, so the rest of the pipeline is skipped
        await context.Response.WriteAsync("Healthy");
    }
}
