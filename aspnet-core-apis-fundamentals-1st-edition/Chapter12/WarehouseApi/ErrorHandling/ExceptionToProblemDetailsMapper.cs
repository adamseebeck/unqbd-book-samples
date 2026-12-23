using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Exceptions;

namespace WarehouseApi.ErrorHandling;

public class ExceptionToProblemDetailsMapper : IExceptionToProblemDetailsMapper
{
    public bool CanMap(Exception exception) => true;

    public ProblemDetails Map(Exception exception, HttpContext context)
    {
        return exception switch
        {
            DomainException domainEx => MapDomainException(domainEx, context),
            _ => MapUnexpectedException(exception, context)
        };
    }

    private ProblemDetails MapDomainException(DomainException exception, HttpContext context)
    {
        var problem = new ProblemDetails
        {
            Type = exception.ErrorType,
            Title = GetTitleForStatusCode(exception.StatusCode),
            Status = exception.StatusCode,
            Detail = exception.Message,
            Instance = context.Request.Path
        };

        AddDomainSpecificExtensions(problem, exception);
        AddCorrelationIdExtension(problem, context);

        return problem;
    }

    private void AddDomainSpecificExtensions(ProblemDetails problem, DomainException exception)
    {
        problem.Extensions["errorCode"] = exception.GetType().Name;

        switch (exception)
        {
            case InsufficientStockException stockEx:
                problem.Extensions["sku"] = stockEx.Sku;
                problem.Extensions["warehouseCode"] = stockEx.WarehouseCode;
                problem.Extensions["requestedQuantity"] = stockEx.RequestedQuantity;
                problem.Extensions["availableQuantity"] = stockEx.AvailableQuantity;
                break;

            case ConflictException conflictEx:
                problem.Extensions["conflictReason"] = conflictEx.ConflictReason;
                break;

            case NotFoundException notFound:
                problem.Extensions["resourceType"] = notFound.ResourceType;
                problem.Extensions["resourceId"] = notFound.ResourceId;
                break;

            case ValidationException validationEx:
                problem.Extensions["validationErrors"] = validationEx.Errors;
                break;
        }
    }

    private ProblemDetails MapUnexpectedException(Exception exception, HttpContext context)
    {
        var isDevelopment = IsDevelopmentEnvironment(context);

        var problem = new ProblemDetails
        {
            Type = "https://api.warehouse.com/errors/internal-server-error",
            Title = "An unexpected error occurred",
            Status = StatusCodes.Status500InternalServerError,
            Detail = isDevelopment ? exception.Message : "Please contact support with the provided trace identifier.",
            Instance = context.Request.Path
        };

        if (isDevelopment)
        {
            problem.Extensions["stackTrace"] = exception.StackTrace;
        }

        AddCorrelationIdExtension(problem, context);
        return problem;
    }

    private void AddCorrelationIdExtension(ProblemDetails problem, HttpContext context)
    {
        if (context.Items.TryGetValue("CorrelationId", out var correlationId))
        {
            problem.Extensions["correlationId"] = correlationId?.ToString();
        }
    }

    private string GetTitleForStatusCode(int statusCode) => statusCode switch
    {
        StatusCodes.Status404NotFound => "Resource Not Found",
        StatusCodes.Status409Conflict => "Conflict",
        StatusCodes.Status422UnprocessableEntity => "Validation Failed",
        _ => "Error"
    };

    private bool IsDevelopmentEnvironment(HttpContext context)
    {
        return context.RequestServices
            .GetService<IHostEnvironment>()?
            .IsDevelopment() ?? false;
    }
}
