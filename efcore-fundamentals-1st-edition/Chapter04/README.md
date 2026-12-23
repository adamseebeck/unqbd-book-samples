# Chapter 4: Creating and Managing Migrations

The RetailInventory solution with three migrations: InitialCreate, SeedCategories and SeedProducts.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line
- For the dotnet ef commands: dotnet tool install --global dotnet-ef --version 10.0.*

## How to run it

Open RetailInventory.slnx in Visual Studio, set RetailInventory.Api as the startup project and run it. From the command line, in this folder:

    dotnet run --project RetailInventory.Api

In development the application applies the migrations at startup. This creates the RetailInventoryDev database with three categories and two products.

If you built the solution yourself from the chapter, you already have a RetailInventoryDev database with its own migration history. Change the database name in RetailInventory.Api/appsettings.Development.json before you run this copy.

To create the SQL script for production:

    dotnet ef migrations script --idempotent --output "scripts/production-migration.sql" --project RetailInventory.Data --startup-project RetailInventory.Api
