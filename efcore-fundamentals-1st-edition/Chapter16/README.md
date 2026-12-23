# Chapter 16: Diagnostics, Monitoring, and Best Practices

The InventoryManagement solution from Chapter 15 with query tags, log scopes, a slow query interceptor and a detailed health check.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

1. Open InventoryManagement.slnx in Visual Studio.
2. In the Package Manager Console, choose InventoryManagement.Data as the default project and run Update-Database. Until you do, /health reports Unhealthy. If you created InventoryDev with your own migration, use another database name in appsettings.Development.json.
3. Run InventoryManagement.API and open /health. After you have placed an order with POST /api/orders, open /api/order/1 and look for the comment "API: GetOrder" and the RequestId in the console window.

From the command line, in this folder:

    dotnet tool install --global dotnet-ef --version 10.0.*
    dotnet ef database update --project InventoryManagement.Data --startup-project InventoryManagement.API
    dotnet run --project InventoryManagement.API

## Where to look

- InventoryManagement.API/Program.cs: the Full Example, together with the parts kept from Chapter 15
- InventoryManagement.API/SlowQueryInterceptor.cs: reports commands that take longer than 500 milliseconds
- InventoryManagement.API/EfCoreDiagnosticObserver.cs: the alternative from Step 5, not registered in Program.cs
- InventoryManagement.API/Controllers/OrderController.cs: a tagged query, with the OrderDto class and the MapToDto method that the chapter does not print
- InventoryManagement.Application/OrderProcessingService.cs: FetchOrderForProcessingAsync, the tagged query from Step 2

The API has no permission checks, so do not publish it as it is.
