# Chapter 14: Advanced Modeling Techniques

A small solution, RetailSystem, that shows inheritance in one table, owned addresses, value converters, shadow properties, soft deletes, and a raw SQL report.

- RetailSystem.Domain: the entities. The chapter asks you to copy SupportingEntities.cs, which has OrderItem, Supplier and OrderStatus, into your own Domain project.
- RetailSystem.Data: the DbContext, the Money converter, and the supplier report
- RetailSystem.Demo: a console program that removes a product and an order, then shows that both rows are still in the database

## What you need

- .NET 10 SDK
- SQL Server LocalDB, which comes with Visual Studio 2026

## Run it

From this folder:

```
dotnet run --project RetailSystem.Demo
```

The program creates a LocalDB database named RetailSystemDemo and starts it empty on every run. To use another SQL Server, pass a connection string. Warning: the program deletes the database named in that string and creates it again, so do not name one that you want to keep:

```
dotnet run --project RetailSystem.Demo -- "Server=your-server;Database=RetailSystemDemo;Trusted_Connection=True;TrustServerCertificate=True"
```
