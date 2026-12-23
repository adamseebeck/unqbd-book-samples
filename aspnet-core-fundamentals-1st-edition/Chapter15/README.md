# Chapter 15: Testing ASP.NET Core Applications

- `AdventureWorks.slnx`: start here. It opens the Core, Infrastructure, and Web projects that the chapter tests.
- `AdventureWorks.Finished.slnx`: the same projects with both finished test projects.
- `Finished/AdventureWorks.Tests`: the tests of Steps 1 to 5, and the `GlobalUsings.cs` file that the chapter tells you to copy.
- `Finished/AdventureWorks.IntegrationTests`: the Full Example.

`InventoryService` and `PaymentService` in the Infrastructure project are stand-ins. They don't call a real system.

## What you need

- The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later).
- SQL Server LocalDB, an option in the Visual Studio Installer. For another local SQL Server, change the `Server` value in `CustomWebApplicationFactory.cs` and `AdventureWorksWebApplicationFactory.cs`.

## Run the tests

```
dotnet test AdventureWorks.Finished.slnx
```

The tests create two databases, `AdventureWorks_Test` and `AdventureWorks_IntegrationTest`, and delete every row in them between tests. The fixtures refuse to reset a database with any other name. Don't keep data you need in a database with one of these names. The build shows a few nullable warnings in the fixtures, which you can ignore.
