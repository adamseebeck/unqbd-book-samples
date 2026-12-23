using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Database configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity configuration
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 12;
    options.Lockout.MaxFailedAccessAttempts = 5;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Cookie settings: AddIdentity already registered the cookie scheme
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Authentication configuration: add JWT Bearer next to the cookie
builder.Services.AddAuthentication()
.AddJwtBearer("Bearer", options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        // WARNING: Use asymmetric keys (RSA/ECDSA) in production. Symmetric keys are for development only.
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();
builder.Services.AddRazorPages();
builder.Services.AddValidation();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IClaimsTransformation, ApplicationClaimsTransformation>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

string GenerateRefreshToken()
{
    var randomNumber = new byte[32];
    using var rng = RandomNumberGenerator.Create();
    rng.GetBytes(randomNumber);
    return Convert.ToBase64String(randomNumber);
}

string HashToken(string token)
{
    return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

// Razor Pages (Cookie auth)
app.MapStaticAssets();
app.MapRazorPages();

// API endpoints (JWT auth)
app.MapPost("/api/auth/register", async (
    RegisterRequest request,
    UserManager<ApplicationUser> userManager) =>
{
    var user = new ApplicationUser
    {
        UserName = request.Email, Email = request.Email, FullName = request.FullName
    };

    var result = await userManager.CreateAsync(user, request.Password);
    return result.Succeeded ? Results.Created() : Results.BadRequest(result.Errors);
}).AllowAnonymous();

app.MapPost("/api/auth/login", async (
    LoginRequest request,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ITokenService tokenService,
    ApplicationDbContext dbContext,
    HttpContext httpContext) =>
{
    var user = await userManager.FindByEmailAsync(request.Email);
    if (user == null)
        return Results.Unauthorized();

    // Counts failed attempts and honors the lockout settings above
    var result = await signInManager.CheckPasswordSignInAsync(
        user, request.Password, lockoutOnFailure: true);
    if (!result.Succeeded)
        return Results.Unauthorized();

    var accessToken = tokenService.GenerateAccessToken(user);
    var refreshToken = GenerateRefreshToken();

    dbContext.RefreshTokens.Add(new RefreshToken
    {
        Token = HashToken(refreshToken), // Store only the hash
        UserId = user.Id,
        Expires = DateTime.UtcNow.AddDays(7),
        Created = DateTime.UtcNow,
        CreatedByIp = httpContext.Connection.RemoteIpAddress?.ToString()
    });

    await dbContext.SaveChangesAsync();

    return Results.Ok(new { AccessToken = accessToken, RefreshToken = refreshToken });
}).AllowAnonymous();

app.MapPost("/api/auth/refresh", async (
    RefreshTokenRequest request,
    ApplicationDbContext dbContext,
    ITokenService tokenService) =>
{
    var tokenHash = HashToken(request.RefreshToken);
    var refreshToken = await dbContext.RefreshTokens
        .Include(r => r.User)
        .FirstOrDefaultAsync(r => r.Token == tokenHash);

    if (refreshToken == null)
        return Results.Unauthorized();

    // Revoke every refresh token of this user. Access tokens already
    // issued work until they expire, and page sign-ins (cookies) stay valid.
    Task EndSessionsAsync() => dbContext.RefreshTokens
        .Where(r => r.UserId == refreshToken.UserId && r.Revoked == null)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(r => r.Revoked, DateTime.UtcNow));

    // A replaced token is used again, so someone may have a copy
    if (refreshToken.ReplacedByToken != null)
        await EndSessionsAsync();

    if (!refreshToken.IsActive)
        return Results.Unauthorized();

    var newToken = GenerateRefreshToken();
    var newRefreshToken = new RefreshToken
    {
        Token = HashToken(newToken),
        UserId = refreshToken.UserId,
        Expires = DateTime.UtcNow.AddDays(7),
        Created = DateTime.UtcNow
    };

    refreshToken.Revoked = DateTime.UtcNow;
    refreshToken.ReplacedByToken = newRefreshToken.Token;

    dbContext.RefreshTokens.Add(newRefreshToken);
    try
    {
        await dbContext.SaveChangesAsync();
    }
    catch (DbUpdateConcurrencyException)
    {
        // Another request used this token at the same moment
        await EndSessionsAsync();
        return Results.Unauthorized();
    }

    var accessToken = tokenService.GenerateAccessToken(refreshToken.User);

    return Results.Ok(new { AccessToken = accessToken, RefreshToken = newToken });
}).AllowAnonymous();

app.MapGet("/api/protected/data", [Authorize(AuthenticationSchemes = "Bearer")]
    (ClaimsPrincipal user) =>
{
    return Results.Ok(new { Message = $"Hello {user.Identity?.Name}" });
});

app.Run();

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<RefreshToken> RefreshTokens { get; set; }
}

public record LoginRequest([Required] string Email, [Required] string Password);
public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password,
    [Required] string FullName);
