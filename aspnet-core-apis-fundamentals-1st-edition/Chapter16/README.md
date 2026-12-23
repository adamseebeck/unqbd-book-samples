# Chapter 16: Testing, Performance, and Production Deployment

A small warehouse API with stock reservations, output caching, rate limiting and health checks, plus its unit and integration tests. The Dockerfile, .dockerignore and .github/workflows/dotnet.yml are the deployment files from the chapter.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.

SQL Server LocalDB, which comes with Visual Studio, and the EF Core tool (`dotnet tool install --global dotnet-ef`). The tests need no database.

## How to run the tests

Run `dotnet test` in this folder. Four tests pass.

## How to run the API

1. Create the database: `dotnet ef database update --project WarehouseApi`. The migration is included.
2. Add a product and its stock. Run this SQL on the WarehouseChapter16 database, for example in SQL Server Object Explorer in Visual Studio:

       INSERT INTO Products (Id, Sku, Name, UnitPrice, IsActive)
       VALUES (NEWID(), 'SKU-1', 'Blue pallet', 10, 1);
       INSERT INTO StockItems (Id, ProductSku, WarehouseCode, OnHandQuantity, ReservedQuantity, ReorderThreshold)
       VALUES (NEWID(), 'SKU-1', 'WH-01', 100, 0, 10);

3. Run `dotnet user-jwts create --project WarehouseApi` and copy the token it prints.
4. Run `dotnet run --project WarehouseApi`, or start WarehouseApi from Visual Studio. It answers on http://localhost:5080.

| Request | Result |
| --- | --- |
| GET /api/v1/products?search=pallet | 200, no token needed |
| GET /health | 200, no token needed |
| GET /api/v1/warehouses/WH-01/stock | 200 with the token, 401 without it |
| POST /api/v1/orders | 201 with the token, 401 without it |

Send the token in an Authorization header, after the word Bearer and a space. The body for the order is:

    { "customerReference": "CUST-1", "warehouseCode": "WH-01", "lines": [ { "productSku": "SKU-1", "quantity": 5 } ] }

The token works only in the Development environment on your own computer. After ten orders in a minute, the next two requests wait until the minute is over. Any more during that time get 429.

## Before you deploy

Replace warehouseacr, warehouse-api and warehouse-rg in the workflow file with your own names, and follow Steps 10 and 11 of the chapter first.

The deployed API needs your identity provider. Add these two settings for the app and for the slot, or every token gets 401:

    Authentication__Schemes__Bearer__Authority=<address of your provider>
    Authentication__Schemes__Bearer__ValidAudiences__0=<audience of your API>
