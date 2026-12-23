# Chapter 5: Controllers and Minimal APIs

The Full Example: one product catalog served twice, by an MVC controller under /api/v1 and by Minimal API endpoints under /api/v2. Both use the same service in ProductCatalog.Core.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open ProductCatalog.slnx in Visual Studio, set ProductCatalog.Web as the startup project and run it. From the command line:

    dotnet run --project ProductCatalog.Web

Open /swagger on the address it prints. Good first requests:

- GET /api/v1/products and GET /api/v2/products
- GET /api/v2/products?q=phone
- POST /api/v2/products with {"name":"Desk","price":120,"sku":"DES-1001"}
- The same POST with "sku":"desk", which returns 400 with the validation errors

There is no sign-in, so anyone who can reach the application can change products. Chapters 8 and 9 cover sign-in and authorization.

Products are kept in memory and are lost when the application stops.
