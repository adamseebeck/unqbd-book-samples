# Chapter 14: OpenAPI, Swagger, and API Versioning

- `CommerceApi`: the Full Example. Two versions of a products API, chosen with the `X-API-Version` header, with one OpenAPI document for each version and JWT sign-in.
- `CommerceApi.Swashbuckle`: the code of Steps 1 to 5, with Swagger UI at `/docs`. It has no sign-in.

`Products.cs` holds the product records and a service with two products in memory.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later).

## Run it

```
cd CommerceApi
dotnet user-jwts create
dotnet run
```

`dotnet user-jwts create` makes a test token for your own computer, prints it, and saves the settings that `AddJwtBearer` reads. Paste the token into `CommerceApi.http` and send the requests. The OpenAPI documents are at `/openapi/v1.json` and `/openapi/v2.json`, in the Development environment only.

The build shows warnings AV0027, AV0029, and AV0030. They recommend the separate Asp.Versioning.OpenApi package, which this example doesn't need.
