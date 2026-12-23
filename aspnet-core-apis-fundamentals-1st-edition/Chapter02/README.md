# Chapter 2: Project Setup, Configuration, and Tooling

The start of the Warehouse API: typed settings read from appsettings.json with the options pattern. Chapters 3 to 8 continue from this project.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open WarehouseApi/WarehouseApi.csproj in Visual Studio and run it. From the command line, in this folder:

    dotnet run --project WarehouseApi

The console window shows the address. The requests below are also in WarehouseApi/WarehouseApi.http.

Good first requests:

- GET /api/health/config

The connection string is only read, not opened, so no database is needed.
