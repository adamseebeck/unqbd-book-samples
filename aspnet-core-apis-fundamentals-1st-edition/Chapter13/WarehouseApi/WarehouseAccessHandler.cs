using Microsoft.AspNetCore.Authorization;

public class WarehouseAccessHandler : AuthorizationHandler<WarehouseAccessRequirement>
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public WarehouseAccessHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        WarehouseAccessRequirement requirement)
    {
        if (context.User.IsInRole(UserRoles.Supervisor))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.Request.RouteValues.TryGetValue("warehouseId", out var warehouseIdValue) != true)
        {
            return Task.CompletedTask;
        }

        var warehouseId = warehouseIdValue?.ToString();
        if (string.IsNullOrEmpty(warehouseId))
        {
            return Task.CompletedTask;
        }

        var userWarehouseId = context.User.FindFirst("WarehouseId")?.Value;
        if (userWarehouseId != warehouseId)
        {
            return Task.CompletedTask;
        }

        bool hasPermission = requirement.RequiredPermission switch
        {
            Permissions.Read => context.User.IsInRole(UserRoles.WarehouseStaff) ||
                               context.User.IsInRole(UserRoles.IntegrationClient),
            Permissions.Adjust => context.User.IsInRole(UserRoles.WarehouseStaff),
            Permissions.Fulfill => context.User.IsInRole(UserRoles.WarehouseStaff),
            _ => false
        };

        if (hasPermission)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
