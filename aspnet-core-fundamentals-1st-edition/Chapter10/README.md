# Chapter 10: Entity Framework Core Integration and Data Access Patterns

An order API in three projects. It creates orders inside a transaction, detects two people editing the same order, and shows each user only their own orders.

## What you need

- .NET 10 SDK, or Visual Studio 2026
- SQL Server LocalDB (installed with Visual Studio)

## Run it

1. Create the database. In Visual Studio, open AdventureWorks.slnx, set AdventureWorks.Web as the startup project, choose AdventureWorks.Infrastructure as the Default project in the Package Manager Console, and run `Update-Database`. From a command line, run `dotnet ef database update -p AdventureWorks.Infrastructure -s AdventureWorks.Web` (this needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`).
2. Start AdventureWorks.Web.
3. `POST /dev/seed` adds two products with stock, an empty second storage place for the keyboard, and the customers alice and bob. It returns the IDs you need.
4. `POST /dev/login/alice` signs you in. Use `warehouse` instead of `alice` to move stock.
5. `POST /orders` with `{ "orderNumber": "A-1", "items": [ { "productId": "<ID from step 3>", "quantity": 1 } ] }` places an order. It returns the order's `id` and `rowVersion`.
6. `PUT /orders/{id}` with `{ "orderNumber": "A-2", "notes": "Call first", "rowVersion": "<value from step 5>" }` changes the order. Change the notes and send it again with the same `rowVersion` and you get 409, because the order now has a new one. `PUT /api/orders/{id}` is the controller version. Sign in as bob, and both return 404 for alice's order.
7. `GET /orders`, `GET /orders/summary` and `GET /orders/{id}` show the signed-in user's own orders.

The two /dev endpoints exist only in Development. Use the login from Chapter 8 in a real application.
