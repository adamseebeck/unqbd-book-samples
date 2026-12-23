# Chapter 3: Middleware and the HTTP Request Pipeline

- ECommerceApi is the Full Example from Chapter 3.
- MiddlewarePipelineDemo is the project from the steps, as it stands after Step 7. It includes ApiKeyValidationMiddleware.cs and one extra endpoint, /api/items/{id}, to try the API key check.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.

## How to run them

Open a project in Visual Studio and press F5, or run `dotnet run` in its folder. ECommerceApi answers on https://localhost:7003 and MiddlewarePipelineDemo on https://localhost:7004. The .http file in each project holds requests you can send from Visual Studio.

MiddlewarePipelineDemo refuses every /api request until you set an API key. Store one in User Secrets by running this in the project folder:

    dotnet user-secrets init
    dotnet user-secrets set "ApiKey" "my-local-key"

ECommerceApi has no sign-in. Chapter 8 adds it.
