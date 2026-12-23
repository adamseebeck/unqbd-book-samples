# Chapter 2: Project Setup and Configuration

The RetailInventory solution from the chapter: an API project, a Data project with RetailDbContext, and an empty Domain project.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open RetailInventory.slnx in Visual Studio, set RetailInventory.Api as the startup project and run it. From the command line, in this folder:

    dotnet run --project RetailInventory.Api

Then open http://localhost:5002/openapi/v1.json to see that the API answers. There are no entities or controllers yet, so the application does not connect to the database in this chapter.

To use another SQL Server, change DefaultConnection in RetailInventory.Api/appsettings.Development.json.
