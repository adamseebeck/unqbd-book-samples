public record PolicyConfiguration(IAuthorizationRequirement[] Requirements);

public interface IPolicyConfigurationRepository
{
    Task<PolicyConfiguration> GetPolicyAsync(string policyName);
}

public class PolicyConfigurationRepository : IPolicyConfigurationRepository
{
    public Task<PolicyConfiguration> GetPolicyAsync(string policyName)
    {
        var role = policyName["Dynamic:".Length..];
        return Task.FromResult(new PolicyConfiguration([new RolesAuthorizationRequirement([role])]));
    }
}
