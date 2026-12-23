using Azure.Identity;
using InventoryManagement.Application;
using InventoryManagement.Data;
using InventoryManagement.Data.Reporting;
using InventoryManagement.Data.Repositories;
using Microsoft.EntityFrameworkCore;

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

// Configure DbContext with environment-specific resiliency
builder.Services.AddDbContext<InventoryDbContext>((serviceProvider, options) =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var environment = serviceProvider.GetRequiredService<IWebHostEnvironment>();
    var connectionString = configuration.GetConnectionString("DefaultConnection");

    if (string.IsNullOrEmpty(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'DefaultConnection' not found.");
    }

    options.UseSqlServer(connectionString, sqlOptions =>
    {
        if (environment.IsProduction())
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: new[] { 4060, 40197, 40501 });
            sqlOptions.CommandTimeout(60);
        }
        else if (environment.IsStaging())
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null);
            sqlOptions.CommandTimeout(30);
        }

        sqlOptions.MigrationsAssembly("InventoryManagement.Data");
    });
});

// Add health checks for database connectivity
builder.Services.AddHealthChecks()
    .AddDbContextCheck<InventoryDbContext>(
        name: "inventory_database",
        tags: new[] { "db", "sql" });

builder.Services.AddControllers();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<OrderProcessingService>();
builder.Services.AddScoped<InventoryReportingRepository>();
builder.Services.AddScoped<InventoryOptimizationService>();
builder.Services.AddOpenApi();

var app = builder.Build();

// Verify database connectivity on startup (optional)
if (app.Environment.IsProduction())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

    try
    {
        if (!await dbContext.Database.CanConnectAsync())
        {
            throw new InvalidOperationException("The database cannot be reached.");
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Database connectivity check failed");
        throw;
    }
}

// Configure middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.UseMiddleware<RequestTimingMiddleware>();

app.UseHealthChecks("/health");
app.MapControllers();

app.Run();
