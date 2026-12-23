using Asp.Versioning;
using Asp.Versioning.Conventions;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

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

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Commerce API",
        Version = "v1",
        Description = "Product catalog and order management endpoints"
    });

    options.SwaggerDoc("v2", new OpenApiInfo
    {
        Title = "Commerce API",
        Version = "v2",
        Description = "Enhanced product catalog with inventory integration"
    });
});

builder.Services.AddControllers();
builder.Services.AddScoped<IProductService, ProductService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Commerce API v1");
        options.SwaggerEndpoint("/swagger/v2/swagger.json", "Commerce API v2");
        options.RoutePrefix = "docs";
        options.DocumentTitle = "Commerce API Documentation";
    });
}

var versionSet = app.NewApiVersionSet()
    .HasApiVersion(1, 0)
    .HasApiVersion(2, 0)
    .ReportApiVersions()
    .Build();

app.MapGet("/api/products", async (IProductService service) =>
{
    var products = await service.GetAllAsync();
    return TypedResults.Ok(products);
})
.WithApiVersionSet(versionSet)
.MapToApiVersion(1, 0)
.WithName("GetProductsV1");

app.MapGet("/api/products", async (IProductService service, CancellationToken ct) =>
{
    var products = await service.GetAllDetailedAsync(ct);
    return TypedResults.Ok(products);
})
.WithApiVersionSet(versionSet)
.MapToApiVersion(2, 0)
.WithName("GetProductsV2");

app.MapControllers();

app.Run();
