using Azure.Identity;
using InventoryManagement.API;
using InventoryManagement.Application;
using InventoryManagement.Data;
using InventoryManagement.Data.Reporting;
using InventoryManagement.Data.Repositories;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Configure Azure Key Vault for production secrets
if (builder.Environment.IsProduction())
{
    var keyVaultUrl = builder.Configuration["KeyVault:Url"];
    if (!string.IsNullOrEmpty(keyVaultUrl))
    {
        builder.Configuration.AddAzureKeyVault(
            new Uri(keyVaultUrl),
            new DefaultAzureCredential());
    }
}

// Show the request ID next to every log entry, including the SQL
builder.Logging.AddSimpleConsole(options => options.IncludeScopes = true);

// Configure DbContext with diagnostics
builder.Services.AddDbContext<InventoryDbContext>((serviceProvider, options) =>
{
    var connectionString = builder.Configuration
        .GetConnectionString("DefaultConnection");


    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
    });

    // Add interceptors for cross-cutting concerns
    options.AddInterceptors(
        new SlowQueryInterceptor(
            serviceProvider.GetRequiredService<ILogger<SlowQueryInterceptor>>()));

    // Environment-specific logging
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging()
               .EnableDetailedErrors();
    }
});

// Health checks with database validation
builder.Services.AddHealthChecks()
    .AddDbContextCheck<InventoryDbContext>(
        name: "inventory_database",
        customTestQuery: async (context, ct) =>
        {
            await context.Database.ExecuteSqlRawAsync("SELECT 1", ct);
            var pending = await context.Database.GetPendingMigrationsAsync(ct);
            return !pending.Any();
        });

builder.Services.AddControllers();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<OrderProcessingService>();
builder.Services.AddScoped<InventoryReportingRepository>();
builder.Services.AddScoped<InventoryOptimizationService>();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.UseMiddleware<RequestTimingMiddleware>();

app.MapControllers();
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            timestamp = DateTime.UtcNow,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                duration = e.Value.Duration.TotalMilliseconds
            })
        });
        await context.Response.WriteAsync(result);
    }
});

app.Run();
