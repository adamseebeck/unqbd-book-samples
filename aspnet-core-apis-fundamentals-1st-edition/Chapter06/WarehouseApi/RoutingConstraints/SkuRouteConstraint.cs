using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;

namespace WarehouseApi.RoutingConstraints;

public class SkuRouteConstraint : IRouteConstraint
{
    private static readonly Regex SkuPattern = new Regex(@"^[A-Z]{3}\d{4}$", RegexOptions.Compiled);

    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection)
    {
        if (values.TryGetValue(routeKey, out var value) && value is string sku)
        {
            return SkuPattern.IsMatch(sku);
        }

        return false;
    }
}
