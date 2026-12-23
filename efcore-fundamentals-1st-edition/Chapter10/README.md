# Chapter 10: Integrating with ASP.NET Core

The InventoryManagement solution from Chapter 9 with the Program.cs from the Full Example, a database health check and the request timing middleware.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open InventoryManagement.slnx in Visual Studio. In the Package Manager Console, choose InventoryManagement.Data as the default project and run `Update-Database`. From the command line, in this folder:

    dotnet ef database update --project InventoryManagement.Data --startup-project InventoryManagement.API
    dotnet run --project InventoryManagement.API

The first command needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`. It creates a LocalDB database named InventoryDev with three sample products, a supplier and a customer.

Then open http://localhost:5010/health. It answers Healthy when the database can be reached. The API description is at http://localhost:5010/openapi/v1.json.

This chapter does not change the model, so an InventoryDev database created from the Chapter09 folder works here too. If you created InventoryDev with your own migration, use another database name in appsettings.Development.json.
