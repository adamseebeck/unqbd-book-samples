var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new MoneyModelBinderProvider());
    options.ModelBinderProviders.Insert(0, new PaymentInfoModelBinderProvider());
});

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 104857600; // 100 MB
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 104857600;
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<ValidationProblemDetailsFilter>();
});

builder.Services.AddScoped<IOrderService, OrderService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.MapPost("/api/orders/secure", async (OrderDto order, IAntiforgery antiforgery, HttpContext context) =>
{
    if (!await antiforgery.IsRequestValidAsync(context))
    {
        return Results.BadRequest("Missing or invalid antiforgery token");
    }

    // Process order
    return Results.Ok();
})
.WithName("CreateOrder");

app.MapPost("/api/upload-streaming", async (HttpContext context) =>
{
    // Manually validate antiforgery for streaming endpoints
    var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
    if (!context.Request.Headers.ContainsKey("X-CSRF-TOKEN")
        || !await antiforgery.IsRequestValidAsync(context))
    {
        return Results.BadRequest("Missing or invalid antiforgery token");
    }

    if (!MediaTypeHeaderValue.TryParse(
            context.Request.ContentType, out var mediaType)
        || string.IsNullOrEmpty(mediaType.Boundary.Value))
    {
        return Results.BadRequest("Send the file as multipart/form-data");
    }

    var reader = new MultipartReader(
        mediaType.Boundary.Value, context.Request.Body);

    var section = await reader.ReadNextSectionAsync();
    while (section != null)
    {
        if (section.ContentDisposition?.StartsWith("form-data") == true)
        {
            var fileName = section.GetContentDispositionHeader()?.FileName.Value;
            if (!string.IsNullOrEmpty(fileName))
            {
                // The client's file name is not safe in a path, so store under a generated one
                Directory.CreateDirectory("uploads");
                await using var fileStream = System.IO.File.Create(
                    Path.Combine("uploads", Path.GetRandomFileName()));
                await section.Body.CopyToAsync(fileStream);
            }
        }
        section = await reader.ReadNextSectionAsync();
    }

    return Results.Ok();
}).DisableAntiforgery(); // Disable automatic validation; we handle it manually above

app.MapPost("/api/orders/checked", (CreateOrderCommand command) =>
    Results.Created($"/api/orders/{Guid.NewGuid()}", null))
    .AddEndpointFilter<AsyncValidationFilter<CreateOrderCommand>>();

if (app.Environment.IsDevelopment())
{
    app.MapPost("/api/debug", async (HttpRequest request) =>
    {
        // Return the form or JSON exactly as it arrived
        using var reader = new StreamReader(request.Body);
        return Results.Text(await reader.ReadToEndAsync());
    });
}

app.MapPost("/api/orders", (CreateOrderCommand command) =>
    Results.Created($"/api/orders/{Guid.NewGuid()}", null))
    .AddEndpointFilter<ValidationFilter<CreateOrderCommand>>();

app.Run();
