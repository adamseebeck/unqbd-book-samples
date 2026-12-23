# Chapter 8: Validation and Middleware for Cross-Cutting Concerns

The Warehouse API with validation attributes, exception handling, correlation IDs and CORS.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http. FullExample is the one-file Full Example from the chapter. It has no endpoints until you map your own.

Good first requests:

- POST /api/products with SKU ABC1234 (201)
- POST /api/products with SKU abc-1 (400, with the validation message)
- Any request with an X-Correlation-ID header: the response repeats it

The data is in memory and is lost when the application stops.
