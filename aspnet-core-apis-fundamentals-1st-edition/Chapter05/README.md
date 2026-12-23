# Chapter 5: Routing, Parameters, Model Binding, and Contracts

Product and warehouse endpoints with a custom SKU route constraint, explicit binding attributes and separate request and response records.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http.

Good first requests:

- POST /api/products
- GET /api/products/ABC1234
- GET /api/products?searchTerm=widget&page=1
- GET /api/products/abc-1 (404, because the route constraint rejects it)

The product list starts empty. The data is in memory and is lost when the application stops.
