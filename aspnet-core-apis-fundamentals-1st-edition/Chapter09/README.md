# Chapter 9: Application Layering, Services, and Dependency Injection in Practice

The Warehouse API with its business rules in services, and thin controllers and Minimal API endpoints that call them.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http.

Swagger UI is at /swagger.

Good first requests:

- POST /api/products with SKU ABC1234 (201), then the same request again (409)
- POST /api/warehouses/WH001/stock/ABC1234/adjustments with reason code RECEIPT (201)
- POST /api/orders for that product (201)

The data is in memory and is lost when the application stops.
