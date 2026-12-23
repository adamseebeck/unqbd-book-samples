# Chapter 7: Building Controller-Based APIs

Orders in a controller next to the Minimal API endpoints from earlier chapters.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http.

Good first requests:

- POST /api/orders, then GET the address in the Location header
- PUT /api/orders/{id}/status with { "newStatus": 1 }
- GET /api/orders?status=1

In JSON the status is a number: 0 is Pending, 1 is Allocated, 2 is Fulfilled, 3 is Cancelled. The data is in memory and is lost when the application stops.
