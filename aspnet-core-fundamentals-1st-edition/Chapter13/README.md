# Chapter 13: Designing RESTful APIs

- `OrdersApi`: the Full Example. An Orders API with ProblemDetails errors, paging, sorting, and Link headers.
- `OrdersApi.Steps`: the code of Steps 1 to 6 in one project, including the exception handler, the CSV formatter, and the export endpoint.

`OrderRepository.cs` keeps the orders in memory, so you don't need a database. The orders are gone when the app stops.

The API has no sign-in. Add the authorization from Chapter 9 before you expose it.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later).

## Run it

```
cd OrdersApi
dotnet run
```

Then send the requests in `OrdersApi.http`.
