public class AsyncValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var model = context.Arguments.OfType<T>().FirstOrDefault();
        if (model == null) return await next(context);

        var validationContext = new ValidationContext(model, context.HttpContext.RequestServices, null);
        var results = new List<ValidationResult>();

        // DataAnnotations validation (sync)
        if (!Validator.TryValidateObject(model, validationContext, results, true))
        {
            return Results.BadRequest(new ValidationProblemDetails(
                results.GroupBy(r => r.MemberNames.FirstOrDefault() ?? string.Empty)
                       .ToDictionary(g => g.Key, g => g.Select(r => r.ErrorMessage!).ToArray())));
        }

        // Async service validation example
        var service = context.HttpContext.RequestServices.GetRequiredService<IOrderService>();
        if (model is CreateOrderCommand cmd && !await service.IsCustomerActiveAsync(cmd.CustomerId))
        {
            return Results.BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { { "CustomerId", new[] { "Customer account is suspended" } } }));
        }

        return await next(context);
    }
}
