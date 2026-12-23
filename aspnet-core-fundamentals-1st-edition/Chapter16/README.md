# Chapter 16: Observability and Diagnostics in Production Systems

The Full Example from the chapter: an order API with JSON logs and correlation IDs, OpenTelemetry traces and metrics, a database health check, and a custom counter.

## What you need
- .NET 10 SDK, or Visual Studio 2026
- SQL Server LocalDB, which Visual Studio installs
- Optional: a collector that accepts OTLP on http://localhost:4317. Without one the API still runs, and traces and metrics are dropped.

## How to run it
1. Open OrderProcessingApi.csproj in Visual Studio.
2. In the Package Manager Console, run `Update-Database` to create the OrderMonitoring database. From a command line, run `dotnet ef database update` in the project folder (this needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`).
3. Start the project and send the requests in OrderProcessingApi.http.

`/health/ready` returns 503 until the database exists. Change the connection string and the collector address in appsettings.json.
