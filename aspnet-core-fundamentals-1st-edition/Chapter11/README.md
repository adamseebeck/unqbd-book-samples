# Chapter 11: Application Services and Architectural Patterns

An order API with a service layer, repositories, a unit of work, and a logging decorator.

## What you need

- .NET 10 SDK, or Visual Studio 2026
- SQL Server LocalDB (installed with Visual Studio)

## Run it

1. Create the database. In the Visual Studio Package Manager Console, run `Update-Database`. From a command line, run `dotnet ef database update` (this needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`). It also adds one sample product.
2. Start the project.
3. Send `POST /api/orders` or `POST /api/v2/orders` with this body:

   ```json
   {
     "customerId": "11111111-2222-3333-4444-555555555555",
     "items": [ { "productId": "7f1c2d3e-4a5b-4c6d-8e9f-0a1b2c3d4e5f", "quantity": 2 } ]
   }
   ```

4. Read the order back with `GET /api/orders/{orderId}`. The console shows the log lines from the decorator.

In Development, `/openapi/v1.json` serves the API description.

The project has no sign-in, so anyone who can reach it can create and read orders. Add authentication before you publish anything built on it.
