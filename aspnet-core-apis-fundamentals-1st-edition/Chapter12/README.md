# Chapter 12: Error Handling and Problem Details

A small Warehouse API that turns domain exceptions into Problem Details responses with a correlation ID. It is the project as it stands after Step 9.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http.

Good first requests:

- GET /api/stock/items/UNKNOWN (404)
- POST /api/stock/adjust with SKU INVALID-SKU (409, with the stock figures)
- POST /api/orders/NOT-FOUND/allocate (404)
- Any of them with an X-Correlation-ID header: the response repeats it as correlationId

The services return sample data and need no database.
