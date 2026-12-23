# Chapter 11: Building Web APIs with EF Core

The InventoryManagement solution from Chapter 10 with ProductsController and OrdersController.

The API has no permission checks, so anyone who can reach it can read customer details, change prices and cancel orders. Add authentication and authorization before you publish anything built on it.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## Files the chapter asks you to copy

- InventoryManagement.API/Models/ProductListDto.cs
- InventoryManagement.API/Models/ProductRequests.cs
- InventoryManagement.API/Models/OrderDtos.cs
- InventoryManagement.Domain/Specifications/OrderSearchSpecification.cs

## How to run it

Open InventoryManagement.slnx in Visual Studio. In the Package Manager Console, choose InventoryManagement.Data as the default project and run `Update-Database`. From the command line, in this folder:

    dotnet ef database update --project InventoryManagement.Data --startup-project InventoryManagement.API
    dotnet run --project InventoryManagement.API

The first command needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`. It creates a LocalDB database named InventoryDev with three sample products, a supplier and a customer.

Then try these requests against http://localhost:5011:

- GET /api/products lists the products with their RowVersion values
- GET /api/products/filter?searchTerm=mouse filters them
- POST /api/orders with the body `{ "customerId": 1, "items": [ { "productId": 1, "quantity": 2 } ] }` creates an order and reduces the stock
- GET /api/orders/1 reads the order back
- DELETE /api/orders/1 cancels it and restores the stock

This chapter does not change the model, so an InventoryDev database created from the Chapter09 folder works here too. If you created InventoryDev with your own migration, use another database name in appsettings.Development.json.
