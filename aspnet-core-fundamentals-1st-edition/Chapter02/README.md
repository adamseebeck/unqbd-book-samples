# Chapter 2: Project Structure and Configuration

AdventureWorks is the Full Example from Chapter 2: a web project, a Core library and an Infrastructure library, with validated options and an order endpoint.

## What you need

- The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.
- SQL Server LocalDB, for the order endpoint.

## How to run it

1. Open AdventureWorks.slnx and store the connection string in User Secrets: right-click AdventureWorks.Web, select Manage User Secrets, and add the ConnectionStrings:DefaultConnection line from Step 5. Or run this in the AdventureWorks.Web folder:

       dotnet user-secrets init
       dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=AdventureWorksDev;Trusted_Connection=True"

2. Start AdventureWorks.Web from Visual Studio, or run `dotnet run` in its folder.
3. Open https://localhost:7002/api/orders/1.

The request fails until the database has an Orders table. Chapter 10 shows how to create one with migrations. To try the endpoint now, open a query on (localdb)\MSSQLLocalDB in SQL Server Object Explorer and run:

    CREATE DATABASE AdventureWorksDev;
    GO
    USE AdventureWorksDev;
    CREATE TABLE Orders (
        Id int IDENTITY PRIMARY KEY,
        CustomerName nvarchar(max) NOT NULL,
        Total decimal(18, 2) NOT NULL);
    INSERT INTO Orders (CustomerName, Total) VALUES ('Sample Customer', 42.50);
    GO

The order endpoint has no sign-in. Chapters 8 and 9 add it.
