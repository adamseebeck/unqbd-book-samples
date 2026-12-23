using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;

public class JwtOptions
{
    public string Authority { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ClockSkewMinutes { get; set; } = 5;
}

public class WarehouseClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var identity = principal.Identity as ClaimsIdentity;

        if (identity == null)
        {
            return Task.FromResult(principal);
        }

        // Add "groups" only if you control who can create groups in your identity provider
        var externalRoleClaims = principal.FindAll("roles").ToList();

        foreach (var claim in externalRoleClaims)
        {
            if (!identity.HasClaim(c => c.Type == ClaimTypes.Role && c.Value == claim.Value))
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, claim.Value));
            }
        }

        var warehouseClaim = principal.FindFirst("warehouse_id") ??
                            principal.FindFirst("warehouseId");

        if (warehouseClaim != null &&
            !identity.HasClaim(c => c.Type == "WarehouseId"))
        {
            identity.AddClaim(new Claim("WarehouseId", warehouseClaim.Value));
        }

        return Task.FromResult(principal);
    }
}

public static class AuthenticationConfiguration
{
    public static IServiceCollection AddWarehouseAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddSingleton<IClaimsTransformation, WarehouseClaimsTransformation>();

        var jwtOptions = configuration.GetSection("Jwt").Get<JwtOptions>();

        if (string.IsNullOrEmpty(jwtOptions?.Authority))
        {
            throw new InvalidOperationException("JWT Authority is not configured.");
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = jwtOptions.Authority;
                options.Audience = jwtOptions.Audience;
                options.TokenValidationParameters.ValidateIssuer = true;
                options.TokenValidationParameters.ValidateAudience = true;
                options.TokenValidationParameters.ValidateLifetime = true;
                options.TokenValidationParameters.ValidateIssuerSigningKey = true;
                options.TokenValidationParameters.ClockSkew =
                    TimeSpan.FromMinutes(jwtOptions.ClockSkewMinutes);

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        var problemDetails = new ProblemDetails
                        {
                            Status = StatusCodes.Status401Unauthorized,
                            Title = "Authentication Failed",
                            Detail = "Invalid or missing authentication credentials",
                            Type = "https://tools.ietf.org/html/rfc7235#section-3.1",
                            Instance = context.Request.Path
                        };
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.Headers.Append("WWW-Authenticate",
                            context.AuthenticateFailure is null
                                ? "Bearer"
                                : "Bearer error=\"invalid_token\"");
                        return context.Response.WriteAsJsonAsync(problemDetails,
                            options: null, contentType: "application/problem+json");
                    },
                    OnForbidden = context =>
                    {
                        var problemDetails = new ProblemDetails
                        {
                            Status = StatusCodes.Status403Forbidden,
                            Title = "Authorization Failed",
                            Detail = "Insufficient permissions to access this resource",
                            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.3",
                            Instance = context.Request.Path
                        };
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return context.Response.WriteAsJsonAsync(problemDetails,
                            options: null, contentType: "application/problem+json");
                    }
                };
            });

        return services;
    }
}
