public class ValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var arg = context.Arguments.OfType<T>().FirstOrDefault();
        if (arg == null) return await next(context);

        var validationContext = new ValidationContext(arg, context.HttpContext.RequestServices, null);
        var results = new List<ValidationResult>();

        if (!Validator.TryValidateObject(arg, validationContext, results, validateAllProperties: true))
        {
            var problemDetails = new ValidationProblemDetails(
                results.GroupBy(r => r.MemberNames.FirstOrDefault() ?? string.Empty)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(r => r.ErrorMessage!).ToArray()))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Failed"
            };
            return Results.Problem(problemDetails);
        }

        return await next(context);
    }
}
