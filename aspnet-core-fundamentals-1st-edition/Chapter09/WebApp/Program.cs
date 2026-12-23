using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add authentication (Bearer tokens, as in the Chapter 8 API)
builder.Services.AddAuthentication().AddJwtBearer();

// Configure authorization with fallback policy using the builder pattern
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build())
    .AddPolicy("AtLeast21", policy =>
        policy.AddRequirements(new MinimumAgeRequirement(21)))
    .AddPolicy("DocumentOwner", policy =>
        policy.AddRequirements(new DocumentOwnerRequirement()));

// Register handlers
builder.Services.AddSingleton<IAuthorizationHandler, MinimumAgeHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, DocumentOwnerHandler>();

// Add claims transformation for database-backed permissions
builder.Services.AddScoped<IClaimsTransformation, ApplicationClaimsTransformation>();

// Add services
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Public endpoint (explicit opt-out)
app.MapGet("/", () => Results.Ok("Public access"))
    .AllowAnonymous();

// Policy-protected endpoint
app.MapGet("/restricted-content", () => Results.Ok("Adult content"))
    .RequireAuthorization("AtLeast21");

// Resource-based authorization endpoint
app.MapGet("/api/documents/{id}", async (
    int id,
    IDocumentRepository repository,
    IAuthorizationService authorizationService,
    ClaimsPrincipal user) =>
{
    var document = await repository.GetByIdAsync(id);

    if (document is null)
    {
        return Results.NotFound();
    }

    var result = await authorizationService.AuthorizeAsync(
        user, document, "DocumentOwner");

    if (!result.Succeeded)
    {
        return Results.Forbid();
    }

    return Results.Ok(document);
});

// Admin-only endpoint using role check (for comparison)
app.MapDelete("/api/documents/{id}", async (
    int id,
    IDocumentRepository repository) =>
{
    await repository.DeleteAsync(id);
    return Results.NoContent();
})
.RequireAuthorization(policy => policy.RequireRole("Admin"));

app.Run();
