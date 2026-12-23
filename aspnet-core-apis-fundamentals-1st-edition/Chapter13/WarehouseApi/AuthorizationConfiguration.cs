using Microsoft.AspNetCore.Authorization;

public static class AuthorizationConfiguration
{
    public static IServiceCollection AddWarehouseAuthorization(
        this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.RequireSupervisor, policy =>
                policy.RequireRole(UserRoles.Supervisor));

            options.AddPolicy(AuthorizationPolicies.RequireWarehouseAccess, policy =>
                policy.Requirements.Add(new WarehouseAccessRequirement(Permissions.Read)));

            options.AddPolicy(AuthorizationPolicies.CanAdjustStock, policy =>
            {
                policy.Requirements.Add(new WarehouseAccessRequirement(Permissions.Adjust));
            });

            options.AddPolicy(AuthorizationPolicies.RequireIntegrationClientOrSupervisor, policy =>
            {
                policy.RequireRole(UserRoles.IntegrationClient, UserRoles.Supervisor);
            });
        });

        services.AddScoped<IAuthorizationHandler, WarehouseAccessHandler>();
        services.AddHttpContextAccessor();

        return services;
    }
}
