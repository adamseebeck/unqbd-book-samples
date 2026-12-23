# Chapter 11: Querying, Updating, Transactions, and Observability

The Warehouse API with a paged stock query, transactional reservations with retries, and traces in the console.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line
- SQL Server Express LocalDB, which is part of the Visual Studio workload for ASP.NET and web development

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http.

In Development the application creates the WarehouseDb database at startup, applies the migrations, and adds three products (ELE0001, ELE0002, OFF0001) with 100 units each in the MAIN warehouse.

If you already have a WarehouseDb database that you made while reading the chapter, delete it first, or the application stops at startup.

Good first requests:

- GET /api/stock?warehouseCode=MAIN
- POST /api/orders without a warehouse code (201). Copy the id from the response.
- POST /api/reservations with that id (200). The order is allocated when every line is reserved.

To delete the database and start again with a new one, run this command in the WarehouseApi folder. It needs the EF Core tool (dotnet tool install --global dotnet-ef --version 10.0.*).

    dotnet ef database drop
