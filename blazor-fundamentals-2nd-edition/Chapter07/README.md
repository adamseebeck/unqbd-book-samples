# Chapter 7: Routing, Navigation, and Layout

The Full Example: route parameters, navigation links and a layout.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open BlazorDemo/BlazorDemo.csproj in Visual Studio and press F5. From the command line:

    dotnet run --project BlazorDemo

Open the address it prints, then try these pages:

- /: links to two users
- /user/Alice: a route parameter and the Go Home button
- /greet and /greet/Sam: an optional parameter
- /about and /contact: simple routes
- /go-home: navigation from code
