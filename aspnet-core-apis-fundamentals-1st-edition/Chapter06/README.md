# Chapter 6: Designing Resources and HTTP Behavior

Stock endpoints with pagination, filtering, precise status codes and idempotent adjustments.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http. FullExample is the one-file Full Example from the chapter; run it with FullExample in place of WarehouseApi.

Good first requests:

- GET /api/warehouses/WH001/stock
- POST /api/warehouses/WH001/stock/SKU1234/adjustments with an Idempotency-Key header (201)
- The same POST again (200, and the stock does not change)
- The same key with another quantity (409)

The data is in memory and is lost when the application stops.
