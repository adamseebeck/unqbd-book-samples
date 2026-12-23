public class DynamicPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _defaultPolicyProvider;
    private readonly IServiceScopeFactory _scopeFactory;

    public DynamicPolicyProvider(
        IOptions<AuthorizationOptions> options,
        IServiceScopeFactory scopeFactory)
    {
        _defaultPolicyProvider = new DefaultAuthorizationPolicyProvider(options);
        _scopeFactory = scopeFactory;
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
    {
        return _defaultPolicyProvider.GetDefaultPolicyAsync();
    }

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
    {
        return _defaultPolicyProvider.GetFallbackPolicyAsync();
    }

    public async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith("Dynamic:", StringComparison.OrdinalIgnoreCase))
        {
            // The provider is a singleton, so open a scope to use the scoped repository
            using var scope = _scopeFactory.CreateScope();
            var repository = scope.ServiceProvider
                .GetRequiredService<IPolicyConfigurationRepository>();
            var config = await repository.GetPolicyAsync(policyName);
            var builder = new AuthorizationPolicyBuilder();

            foreach (var requirement in config.Requirements)
            {
                builder.AddRequirements(requirement);
            }

            return builder.Build();
        }

        return await _defaultPolicyProvider.GetPolicyAsync(policyName);
    }
}
