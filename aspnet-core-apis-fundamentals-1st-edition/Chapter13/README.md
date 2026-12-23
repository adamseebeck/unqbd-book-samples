# Chapter 13: Authentication, Authorization, and Security Boundaries

WarehouseApi is the Full Example: JWT Bearer authentication, role and warehouse policies, CORS, and Problem Details for 401, 403, and 500 responses. It includes the WarehousesController from Step 9. The services return sample data and need no database.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.

## How to run it

1. Create test tokens in the WarehouseApi folder:

       dotnet user-jwts create --audience warehouse-api --name sam --role WarehouseStaff --claim warehouse_id=1
       dotnet user-jwts create --audience warehouse-api --name dana --role Supervisor
       dotnet user-jwts create --audience warehouse-api --name shop --role IntegrationClient

2. Run `dotnet run`, or start the project from Visual Studio. Restart it if it was already running. It answers on http://localhost:5080.
3. Send a token in an Authorization header, after the word Bearer and a space:

| Request | sam | dana | shop |
|---|---|---|---|
| GET /api/stock/1 | 200 | 200 | 403 |
| GET /api/stock/2 | 403 | 200 | 403 |
| POST /api/warehouses/1/adjustments | 200 | 200 | 403 |
| POST /api/orders | 403 | 201 | 201 |

A client can read only the orders it created. Each request can take a few seconds, because the app first looks for the example Authority. The tokens work only in the Development environment on your own computer. For real use, set Jwt:Authority in appsettings.json to your identity provider.
