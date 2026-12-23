# Chapter 4: Minimal APIs Fundamentals

Minimal API endpoints for products, stock levels, stock adjustments and health, grouped in extension methods.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http.

Good first requests:

- GET /products
- GET /warehouses/WH-01/stock/SKU-001
- POST /inventory/adjustments, then read the stock again
- GET /health

The data is in memory and is lost when the application stops.
