public class ApplicationClaimsTransformation : IClaimsTransformation
{
    private readonly IUserService _userService;

    public ApplicationClaimsTransformation(IUserService userService)
    {
        _userService = userService;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
            return principal;

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var existingClaim = principal.FindFirst("tenant_id");

        if (existingClaim != null)
            return principal;

        var tenantId = await _userService.GetTenantIdAsync(userId);

        var identity = (ClaimsIdentity)principal.Identity;
        identity.AddClaim(new Claim("tenant_id", tenantId));

        return principal;
    }
}
