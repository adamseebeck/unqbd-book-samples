using System.Security.Cryptography;
using System.Text;

public class ApiKeyValidationMiddleware : IMiddleware
{
    private readonly byte[] _expectedKey;

    public ApiKeyValidationMiddleware(IConfiguration configuration)
    {
        _expectedKey = Encoding.UTF8.GetBytes(configuration["ApiKey"] ?? string.Empty);
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var suppliedKey = Encoding.UTF8.GetBytes(
            context.Request.Headers["X-API-Key"].ToString());

        // When no ApiKey is configured, every request is refused
        if (_expectedKey.Length == 0 ||
            !CryptographicOperations.FixedTimeEquals(suppliedKey, _expectedKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        await next(context);
    }
}
