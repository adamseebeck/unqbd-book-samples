using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ECommerceApp.Infrastructure.Routing;

public class ProductCategoryConstraint : IRouteConstraint
{
    private static readonly HashSet<string> ValidCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "electronics", "clothing", "home", "garden", "sports", "books"
    };

    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey,
        RouteValueDictionary values, RouteDirection routeDirection)
    {
        if (values.TryGetValue(routeKey, out var value) && value is string stringValue)
        {
            return ValidCategories.Contains(stringValue);
        }
        return false;
    }
}
