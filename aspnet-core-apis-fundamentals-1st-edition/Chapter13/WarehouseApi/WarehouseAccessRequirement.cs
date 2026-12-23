using Microsoft.AspNetCore.Authorization;

public class WarehouseAccessRequirement : IAuthorizationRequirement
{
    public string RequiredPermission { get; }

    public WarehouseAccessRequirement(string requiredPermission)
    {
        RequiredPermission = requiredPermission;
    }
}
