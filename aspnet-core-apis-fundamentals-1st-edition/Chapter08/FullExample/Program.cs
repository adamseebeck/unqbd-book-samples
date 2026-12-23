using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

// Program.cs Configuration
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();
builder.Services.AddControllers();
builder.Services.AddValidation();
builder.Services.AddCors(options =>
{
    options.AddPolicy("IntegrationClients", policy =>
        policy.WithOrigins("https://warehouse-portal.company.com")
              .AllowAnyMethod()
              .AllowAnyHeader());
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseCors("IntegrationClients");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Custom Validation Attributes
public class ValidSkuAttribute : ValidationAttribute
{
    private static readonly Regex SkuPattern = new Regex(
        @"^[A-Z]{3}\d{4}$",
        RegexOptions.Compiled);

    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is not string sku || string.IsNullOrWhiteSpace(sku))
            return new ValidationResult("SKU is required.");

        if (!SkuPattern.IsMatch(sku))
            return new ValidationResult(
                "SKU must be three uppercase letters and four digits (e.g., ABC1234).");

        return ValidationResult.Success;
    }
}

public class ValidReasonCodeAttribute : ValidationAttribute
{
    private static readonly string[] ValidCodes =
        { "RECEIPT", "DAMAGE", "CORRECTION", "CYCLE_COUNT", "RETURN" };

    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is not string code || string.IsNullOrWhiteSpace(code))
            return new ValidationResult("Reason code is required.");

        if (!ValidCodes.Contains(code.ToUpperInvariant()))
            return new ValidationResult(
                $"Reason code must be one of: {string.Join(", ", ValidCodes)}.");

        return ValidationResult.Success;
    }
}

// Request Contracts with Validation
public record CreateProductRequest(
    [Required][ValidSku] string Sku,
    [Required][StringLength(100)] string Name,
    [StringLength(500)] string? Description,
    [Required][Range(0.01, 999999.99)] decimal UnitPrice
);

public record CreateStockAdjustmentRequest(
    [Required][ValidSku] string Sku,
    [Required][StringLength(10)] string WarehouseCode,
    [Required][Range(-10000, 10000)] int? QuantityChange,
    [Required][ValidReasonCode] string ReasonCode,
    [StringLength(250)] string? Notes
);

public record OrderLineRequest(
    [Required][ValidSku] string Sku,
    [Required][Range(1, 10000)] int Quantity
);

public record CreateOrderRequest(
    [Required][StringLength(50)] string CustomerReference,
    [Required][StringLength(10)] string FulfillmentWarehouseCode,
    [Required][MinLength(1)] IReadOnlyList<OrderLineRequest> Lines
);

// Error Response Contract for Unhandled Exceptions
public record ErrorResponse(
    string Type,
    string Title,
    int Status,
    string Detail,
    string Instance,
    string CorrelationId,
    Dictionary<string, string[]>? Errors = null
);

// Correlation Context
public interface ICorrelationContext
{
    string CorrelationId { get; }
    void SetCorrelationId(string correlationId);
}

public class CorrelationContext : ICorrelationContext
{
    private string _correlationId = Guid.NewGuid().ToString("N");

    public string CorrelationId => _correlationId;

    public void SetCorrelationId(string correlationId)
    {
        if (string.IsNullOrWhiteSpace(correlationId))
            throw new ArgumentException("Correlation ID cannot be empty");
        _correlationId = correlationId;
    }
}

// Exception Handling Middleware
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
                "Unhandled exception {CorrelationId}",
                correlationContext.CorrelationId);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 500;

                var response = new ErrorResponse(
                    "https://api.warehouse.com/errors/internal-server-error",
                    "Internal Server Error",
                    500,
                    "An unexpected error occurred.",
                    context.Request.Path,
                    correlationContext.CorrelationId
                );

                await context.Response.WriteAsJsonAsync(
                    response,
                    options: null,
                    contentType: "application/problem+json");
            }
        }
    }
}

// Correlation ID Middleware
public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;
    private const string HeaderName = "X-Correlation-ID";
    private const int MaxLength = 64;

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ICorrelationContext correlationContext)
    {
        var correlationId = GetOrCreateCorrelationId(context);
        correlationContext.SetCorrelationId(correlationId);

        using (_logger.BeginScope(
            new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            context.Response.OnStarting(() =>
            {
                if (!context.Response.Headers.ContainsKey(HeaderName))
                {
                    context.Response.Headers.Append(HeaderName, correlationId);
                }
                return Task.CompletedTask;
            });

            await _next(context);
        }
    }

    private string GetOrCreateCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(HeaderName, out var value) &&
            !string.IsNullOrWhiteSpace(value))
        {
            var id = value.ToString();
            if (id.Length <= MaxLength &&
                id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_'))
            {
                return id;
            }
            _logger.LogWarning("Invalid correlation ID format: {Id}", id);
        }
        return Guid.NewGuid().ToString("N");
    }
}
