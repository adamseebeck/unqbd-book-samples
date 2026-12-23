# Chapter 4: Routing and Endpoint Design

The Full Example: a versioned product API with nested route groups, a custom route constraint, named endpoints and link generation.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open ECommerceApp.slnx in Visual Studio, set ECommerceApp.Web as the startup project and run it. From the command line:

    dotnet run --project ECommerceApp.Web

Open /swagger on the address it prints. Good first requests:

- GET /api/v1/products
- GET /api/v1/products/1 (the response links to the reviews)
- GET /api/v1/products/category/garden
- GET /api/v1/products/category/toys (404, because the constraint rejects it)

POST /api/v1/products/1/reviews returns 401 Unauthorized. Sign-in is covered in Chapter 8.

Products are sample data in memory, and reviews are lost when the application stops.
