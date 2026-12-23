# Chapter 14: API Versioning, OpenAPI Documentation, and Backward Compatibility

WarehouseApi is the Full Example: versions 1 and 2 side by side in the URL path, one OpenAPI document per version, Swagger UI, deprecation headers for version 1, and JSON or XML from the controllers. The services return sample data and need no database.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.

## How to run it

1. Run `dotnet user-jwts create` in the WarehouseApi folder and copy the token it prints.
2. Run `dotnet run`, or start the project from Visual Studio. Restart it if it was already running.
3. Open http://localhost:5080/swagger, click Authorize, and enter the token.
4. Request product ELEC-0001 in V1 and in V2. For XML, send the header `Accept: application/xml`.

The token works only in the Development environment on your own computer. The warehouse endpoints need no token in this example. Add `RequireAuthorization()` to them before you expose them. Any signed-in client can read any order in this example. In a real API, also check that the order belongs to the caller, as in Chapter 13.
