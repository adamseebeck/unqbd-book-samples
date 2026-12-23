# Chapter 13: Performance Optimization Techniques

The InventoryManagement solution from Chapter 12 with the reporting repository, compiled queries, batch updates, split queries and query tags from this chapter.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line
- Docker Desktop, running, only for the tests from Chapter 12

## How to run it

1. Open InventoryManagement.slnx in Visual Studio.
2. In the Package Manager Console, choose InventoryManagement.Data as the default project and run Update-Database. This creates or updates the InventoryDev database. If you created InventoryDev with your own migration, use another database name in appsettings.Development.json.
3. Run InventoryManagement.API and open /api/dashboard.

From the command line, in this folder:

    dotnet tool install --global dotnet-ef --version 10.0.*
    dotnet ef database update --project InventoryManagement.Data --startup-project InventoryManagement.API
    dotnet run --project InventoryManagement.API

The SQL appears in the console window of the API.

## Where to look

- InventoryManagement.Data/Reporting: ReportDtos.cs, CompiledQueries.cs and InventoryReportingRepository.cs
- InventoryManagement.Application: OptimizationDtos.cs and InventoryOptimizationService.cs (the Full Example)
- InventoryManagement.API/Controllers/DashboardController.cs: calls the Full Example

The API has no permission checks, so do not publish it as it is.
