# Chapter 1: Introduction to ASP.NET Core APIs

A small API with one endpoint: it looks up a warehouse by its code.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseIntro/WarehouseIntro.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseIntro

The console window shows the address. The requests below are also in WarehouseIntro/WarehouseIntro.http.

Good first requests:

- GET /api/warehouses/MAIN
- GET /api/warehouses/UNKNOWN (404)

The Full Example in the chapter puts the same types into one Program.cs.
