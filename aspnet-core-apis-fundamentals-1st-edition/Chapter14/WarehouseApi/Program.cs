using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using WarehouseApi.Configuration;
using WarehouseApi.Endpoints;
using WarehouseApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

builder.Services.AddControllers(options =>
{
    options.FormatterMappings.SetMediaTypeMappingForFormat("json", "application/json");
    options.FormatterMappings.SetMediaTypeMappingForFormat("xml", "application/xml");
})
.AddXmlSerializerFormatters();

builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<SecurityRequirementsOperationFilter>();

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
});

builder.Services.AddSingleton<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();

builder.Services.AddAuthentication("Bearer").AddJwtBearer();

builder.Services.AddSingleton<IProductService, SampleProductService>();
builder.Services.AddSingleton<IOrderService, SampleOrderService>();
builder.Services.AddSingleton<IInventoryService, SampleInventoryService>();
builder.Services.AddSingleton<IWarehouseService, SampleWarehouseService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        var descriptions = app.DescribeApiVersions();

        foreach (var description in descriptions)
        {
            var url = $"/swagger/{description.GroupName}/swagger.json";
            var name = description.GroupName.ToUpperInvariant();
            options.SwaggerEndpoint(url, name);
        }
    });
}

var deprecationDate = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
var sunsetDate = new DateTimeOffset(2027, 12, 31, 0, 0, 0, TimeSpan.Zero);

app.Use(async (context, next) =>
{
    var apiVersion = context.RequestedApiVersion;

    if (apiVersion?.MajorVersion == 1)
    {
        context.Response.Headers.Append("Sunset", sunsetDate.ToString("r"));
        context.Response.Headers.Append("Deprecation", $"@{deprecationDate.ToUnixTimeSeconds()}");
    }

    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapWarehouseEndpoints();

app.Run();
