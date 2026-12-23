using AdventureWorks.Core.Interfaces;
using AdventureWorks.Core.Services;
using AdventureWorks.Infrastructure.Data;
using AdventureWorks.Infrastructure.Repositories;
using AdventureWorks.Infrastructure.Services;
using AdventureWorks.Web.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<AdventureWorksDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddTransient<CorrelationIdMiddleware>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok());
app.MapGet("/api/admin/data", () => Results.Ok(new { status = "ok" }))
    .RequireAuthorization(policy => policy.RequireRole("Administrator"));
app.MapControllers();

app.Run();
