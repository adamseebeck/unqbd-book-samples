# Chapter 1: Introduction to ASP.NET Core

Chapter01Sample is the Full Example from Chapter 1: host settings, middleware, a status endpoint and an error handler.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.

## How to run it

Open Chapter01Sample/Chapter01Sample.csproj in Visual Studio and press F5, or run this in the Chapter01Sample folder:

    dotnet run

Then open https://localhost:7001. It redirects to /api/status. If the browser does not trust the certificate, run `dotnet dev-certs https --trust` once.
