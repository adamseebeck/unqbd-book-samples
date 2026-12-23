using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Asp.Versioning.Conventions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

var builder = WebApplication.CreateBuilder(args);

// API Versioning
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new HeaderApiVersionReader("X-API-Version");
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
});

// OpenAPI Generation, one document per API version
builder.Services.AddOpenApi("v1", ConfigureOpenApi);
builder.Services.AddOpenApi("v2", ConfigureOpenApi);

void ConfigureOpenApi(OpenApiOptions options)
{
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;

    // Configure version-specific metadata using IApiVersionDescriptionProvider
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        var versionProvider = context.ApplicationServices.GetRequiredService<IApiVersionDescriptionProvider>();
        var versionDescription = versionProvider.ApiVersionDescriptions
            .FirstOrDefault(v => v.GroupName == context.DocumentName);

        if (versionDescription != null)
        {
            document.Info.Version = versionDescription.ApiVersion.ToString();
            document.Info.Title = "Commerce API";
            document.Info.Description = versionDescription.IsDeprecated
                ? $"This API version is deprecated. Sunset date: {versionDescription.SunsetPolicy?.Date}"
                : "Active API version";
        }

        // Add JWT Bearer security scheme
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes.Add("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter JWT Bearer token"
        });

        return Task.CompletedTask;
    });

    options.AddOperationTransformer<SecurityRequirementsTransformer>();
    options.AddSchemaTransformer<EnumSchemaTransformer>();
}

// Source-generated JSON serialization
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
});

// JWT Bearer authentication (Chapter 8)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();
builder.Services.AddAuthorization();

builder.Services.AddScoped<IProductService, ProductService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // Add SwaggerUI or Scalar middleware here if desired
}

app.UseAuthentication();
app.UseAuthorization();

// Versioned Minimal API endpoints
var versionSet = app.NewApiVersionSet()
    .HasApiVersion(1, 0)
    .HasApiVersion(2, 0)
    .ReportApiVersions()
    .Build();

app.MapGet("/api/products", async (IProductService service) =>
    TypedResults.Ok(await service.GetAllAsync()))
    .WithApiVersionSet(versionSet)
    .MapToApiVersion(1, 0)
    .WithName("GetProductsV1")
    .RequireAuthorization();

app.MapGet("/api/products", async (IProductService service, CancellationToken ct) =>
    TypedResults.Ok(await service.GetAllDetailedAsync(ct)))
    .WithApiVersionSet(versionSet)
    .MapToApiVersion(2, 0)
    .WithName("GetProductsV2")
    .RequireAuthorization();

app.Run();

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(ProductDetailedDto))]
[JsonSerializable(typeof(IEnumerable<ProductDto>))]
[JsonSerializable(typeof(IEnumerable<ProductDetailedDto>))]
[JsonSerializable(typeof(ProblemDetails))]
internal partial class AppJsonSerializerContext : JsonSerializerContext { }

public class SecurityRequirementsTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var hasAuthorize = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<AuthorizeAttribute>().Any();

        if (hasAuthorize)
        {
            operation.Security = new List<OpenApiSecurityRequirement>
            {
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
                }
            };
        }
        return Task.CompletedTask;
    }
}

public class EnumSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        // Type.IsEnum is trim-safe
        if (context.JsonTypeInfo.Type.IsEnum)
        {
            schema.Type = JsonSchemaType.String;
            // Values are handled by UseStringEnumConverter in the serializer context
        }
        return Task.CompletedTask;
    }
}
