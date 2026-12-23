using InventoryManagement.Application;
using InventoryManagement.Data;
using InventoryManagement.Data.Reporting;
using InventoryManagement.Data.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configure DbContext with connection resiliency
builder.Services.AddDbContext<InventoryDbContext>((serviceProvider, options) =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var environment = serviceProvider.GetRequiredService<IHostEnvironment>();

    options.UseSqlServer(
        configuration.GetConnectionString("InventoryDatabase"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);

            if (environment.IsProduction())
            {
                sqlOptions.CommandTimeout(30);
            }
        });

    if (environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});

// Register health checks with database validation
builder.Services.AddHealthChecks()
    .AddDbContextCheck<InventoryDbContext>(
        name: "inventory_database",
        customTestQuery: async (context, cancellationToken) =>
        {
            await context.Database
                .ExecuteSqlRawAsync("SELECT 1", cancellationToken);
            return true;
        });

// Register the Chapter 9 services
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<OrderProcessingService>();
builder.Services.AddScoped<InventoryReportingRepository>();
builder.Services.AddScoped<InventoryOptimizationService>();

builder.Services.AddControllers();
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

// Map health checks before controllers
app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
