public class ApplicationClaimsTransformation : IClaimsTransformation
{
    private readonly IUserRepository _userRepository;

    public ApplicationClaimsTransformation(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return principal;
        }

        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId is null)
        {
            return principal;
        }

        // This method can run more than once for a request,
        // so add the claims only once
        if (principal.HasClaim(c => c.Type is "Permission" or "DateOfBirth"))
        {
            return principal;
        }

        var permissions = await _userRepository.GetPermissionsAsync(userId);
        var dateOfBirth = await _userRepository.GetDateOfBirthAsync(userId);
        var identity = (ClaimsIdentity)principal.Identity;

        foreach (var permission in permissions)
        {
            identity.AddClaim(new Claim("Permission", permission));
        }

        // The age policy in Step 3 reads this claim
        if (dateOfBirth is not null)
        {
            identity.AddClaim(new Claim("DateOfBirth", dateOfBirth.Value.ToString("yyyy-MM-dd")));
        }

        return principal;
    }
}
