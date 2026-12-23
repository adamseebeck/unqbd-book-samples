# Chapter 12: Testing EF Core Applications

The InventoryManagement solution from Chapter 11 with a test project, InventoryManagement.Tests.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line
- Docker Desktop, running, for the tests that use SQL Server

## How to run the tests

Open InventoryManagement.slnx in Visual Studio and use Test Explorer, or run this in this folder:

    dotnet test

The first run downloads the SQL Server image, which can take several minutes. Each test class that uses SqlServerTestFixture gets its own container, and the containers are removed afterward. The tests never use the InventoryDev database.

## Where to look

- Fixtures: the SQL Server, SQLite and In-Memory fixtures, SqliteInventoryDbContext and CustomWebApplicationFactory
- Builders: ProductBuilder and OrderBuilder
- Integration: the tests from the Full Example

The API project is the one from Chapter 11. It has no permission checks, so do not publish it as it is.
