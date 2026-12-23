# Chapter 15: Background Processing and Integration Workflows

WarehouseApi is the Full Example: an API that allocates orders, a bounded in-memory queue, and a background service that creates one shipment for each order. Orders are kept in memory, and Program.cs contains a stand-in for the shipment provider, so you need no database and no provider.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.

## How to run it

1. Run `dotnet user-jwts create --role Supervisor` in the WarehouseApi folder and copy the token it prints.
2. Run `dotnet run`, or start the project from Visual Studio. Restart it if it was already running. It answers on http://localhost:5080.
3. Send the token in an Authorization header, after the word Bearer and a space:

       POST http://localhost:5080/api/v1/orders/11111111-1111-1111-1111-111111111111/allocate
       Content-Type: application/json

       { "warehouseCode": "MAIN" }

   The API returns 202 Accepted.
4. Send GET http://localhost:5080/api/v1/orders/11111111-1111-1111-1111-111111111111 with the same token. The status is Shipped.

There are two more sample orders, 22222222-2222-2222-2222-222222222222 and 33333333-3333-3333-3333-333333333333. The token works only in the Development environment on your own computer.

If you change the port, change BaseUrl in appsettings.Development.json too. A real provider must return the existing shipment when it receives the same Idempotency-Key again. Jobs in the queue are lost when the app stops.
