using Microsoft.AspNetCore.Mvc;
using ECommerceApp.Core.Interfaces;
using ECommerceApp.Core.Services;
using ECommerceApp.Infrastructure.Routing;
using ECommerceApp.Web.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthentication("Cookies").AddCookie(); // Chapter 8 covers this
builder.Services.AddAuthorization();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddSingleton<IReviewService, ReviewService>();

// Register custom route constraints
builder.Services.Configure<RouteOptions>(options =>
{
    options.ConstraintMap.Add("productCategory", typeof(ProductCategoryConstraint));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Map endpoint groups using extension methods
app.MapApiV1Endpoints();

app.Run();
