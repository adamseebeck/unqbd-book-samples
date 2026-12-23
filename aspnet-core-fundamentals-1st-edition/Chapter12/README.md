# Chapter 12: Caching, Rate Limiting, and Resilience

Two projects:

- **FullExample**: the product catalog API from the Full Example. It combines output caching, a Redis cache, per-user rate limits, response compression, and a retrying inventory client.
- **Steps**: the code from Steps 1, 3, 4, and 5, each on its own. It needs no database and no Redis.

## What you need

- .NET 10 SDK, or Visual Studio 2026
- SQL Server LocalDB (installed with Visual Studio), for FullExample
- A Redis server at localhost:6379, for FullExample. If you have none, replace the `AddStackExchangeRedisCache` block in Program.cs with `builder.Services.AddDistributedMemoryCache();`

## Run FullExample

1. Create the database. In the Visual Studio Package Manager Console, run `Update-Database`. From a command line, run `dotnet ef database update` in the FullExample folder. This needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`.
2. Start the project.
3. `POST /dev/login/alice` signs you in with the Admin role, which adding a product needs. Any other name gets the Customer role. This endpoint exists only in Development. Use the login from Chapter 8 in a real application.
4. `POST /api/products` with `{ "name": "Keyboard", "price": 49.50 }` adds a product.
5. `GET /api/products/1` reads it.

`InventoryApi:BaseAddress` in appsettings.json is the address of the inventory service, which answers `GET /stock/{productId}` with `{ "quantity": 42 }`. If nothing runs there, the first read of a product takes up to half a minute while the retries run, and then shows stock 0.

## Run Steps

Start the project and sign in with `POST /dev/login/alice`. Then try:

- `GET /api/user/profile`: cached for five minutes, separately for each user
- `GET /api/user/limited`: 10 requests a minute for each user
- `GET /api/public/data`: a limit shared by everyone
- `POST /api/checkout/A-1`: sends one payment request, without retries, to `PaymentApi:BaseAddress` in appsettings.json
