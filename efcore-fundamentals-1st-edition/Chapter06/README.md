# Chapter 6: Querying Data with LINQ

The RetailInventory solution after Chapter 6. It adds ProductCatalogService (paging, filtering, projections and order details), the IsActive flag on Product and its migration.

The chapter asks you to copy RetailInventory.Api/Services/OrderDetailsDto.cs into the Services folder of your own API project. It has the two result classes of GetOrderDetailsAsync.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line
- For the dotnet ef commands: dotnet tool install --global dotnet-ef --version 10.0.*

## How to run it

Open RetailInventory.slnx in Visual Studio, set RetailInventory.Api as the startup project and run it. From the command line, in this folder:

    dotnet run --project RetailInventory.Api

In development the application applies the migrations at startup and creates the RetailInventoryDev database with three categories and two products. The solution has no controllers yet. The services are registered in Program.cs, ready to be called from your own code.

If you built the solution yourself from the book, you already have a RetailInventoryDev database with its own migration history. Change the database name in RetailInventory.Api/appsettings.Development.json before you run this copy.

The services do not check who is calling them. Add sign-in and permission checks before you expose them through an API.
