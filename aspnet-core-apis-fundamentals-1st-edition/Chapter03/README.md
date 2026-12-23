# Chapter 3: Dependency Injection and Service Lifetimes

Service lifetimes in the Warehouse API: a singleton repository, a scoped service, a factory registration and scope validation.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http. FullExample is the one-file Full Example from the chapter; run it with FullExample in place of WarehouseApi.

Good first requests:

- GET /api/inventory/SKU-001?warehouseCode=WH-01 (the quantity is 0 because the repository starts empty)

To see scope validation stop the application at startup, uncomment the CaptiveDependencyDemoService registration in Program.cs.
