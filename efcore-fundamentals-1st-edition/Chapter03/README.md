# Chapter 3: Modeling Entities and DbContext

The RetailInventory solution with the entities, RetailDbContext and the Fluent API configuration classes from the Full Example.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## Where to look

- RetailInventory.Domain/Entities/Entities.cs: the entity classes
- RetailInventory.Data/Context/RetailDbContext.cs: the DbContext
- RetailInventory.Data/Configurations/Configurations.cs: one configuration class for each entity

## How to run it

Open RetailInventory.slnx in Visual Studio and build it. From the command line, in this folder:

    dotnet build
    dotnet run --project RetailInventory.Api

Then open http://localhost:5003/openapi/v1.json to see that the API answers. The database is created in Chapter 4.
