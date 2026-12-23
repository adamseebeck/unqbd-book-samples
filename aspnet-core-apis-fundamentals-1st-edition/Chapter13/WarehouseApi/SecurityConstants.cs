public static class UserRoles
{
    public const string WarehouseStaff = "WarehouseStaff";
    public const string Supervisor = "Supervisor";
    public const string IntegrationClient = "IntegrationClient";
}

public static class Permissions
{
    public const string Read = "Read";
    public const string Adjust = "Adjust";
    public const string Fulfill = "Fulfill";
}

public static class AuthorizationPolicies
{
    public const string RequireWarehouseAccess = "RequireWarehouseAccess";
    public const string RequireSupervisor = "RequireSupervisor";
    public const string CanAdjustStock = "CanAdjustStock";
    public const string RequireIntegrationClientOrSupervisor = "RequireIntegrationClientOrSupervisor";
}
