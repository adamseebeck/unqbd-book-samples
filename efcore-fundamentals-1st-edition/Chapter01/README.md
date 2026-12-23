# Chapter 1: Introduction to Entity Framework Core and .NET 10

A console application with the RetailDbContext from the chapter and the low-stock query written twice: once with ADO.NET and once with EF Core.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open RetailInventory/RetailInventory.csproj in Visual Studio and run it. From the command line, start in the RetailInventory folder so the application finds appsettings.json:

    cd RetailInventory
    dotnet run

The first run creates a LocalDB database named RetailInventoryIntro with two sample products. Both versions of the query then print the same product:

    ADO.NET: Hand Trowel (Garden), 4 left
    EF Core: Hand Trowel (Garden), 4 left

To use another SQL Server, change DefaultConnection in appsettings.json.

The later chapters build a new solution with its own database, so you can delete RetailInventoryIntro when you are done.
