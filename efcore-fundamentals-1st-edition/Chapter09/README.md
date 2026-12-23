# Chapter 9: Organizing the Data Access Layer

The InventoryManagement solution that Chapters 9 to 16 build on: an API project, a Domain project, a Data project with repositories, a unit of work and specifications, and an Application project with OrderProcessingService.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## Starting files

If you are building the solution yourself, copy these four files into the same places in yours:

- InventoryManagement.Domain/Entities/Entities.cs: the entity classes
- InventoryManagement.Data/Configurations/Configurations.cs: one configuration class for each entity, with the sample data
- InventoryManagement.Data/InventoryDbContext.cs: the DbContext
- InventoryManagement.Application/OrderProcessingModels.cs: the request and result classes that OrderProcessingService uses

## How to run it

Open InventoryManagement.slnx in Visual Studio. In the Package Manager Console, choose InventoryManagement.Data as the default project and run `Update-Database`. From the command line, in this folder:

    dotnet ef database update --project InventoryManagement.Data --startup-project InventoryManagement.API
    dotnet run --project InventoryManagement.API

The first command needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`. It creates a LocalDB database named InventoryDev with three sample products, a supplier and a customer. If you created InventoryDev with your own migration, use another database name in appsettings.Development.json.

Then open http://localhost:5009/openapi/v1.json to see that the API answers. There are no controllers yet: they come in Chapter 11.
