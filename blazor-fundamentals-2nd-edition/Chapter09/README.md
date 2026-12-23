# Chapter 9: Dependency Injection and App Services

The Full Example, a weather forecast service, and one page for each shorter example.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open BlazorDemo/BlazorDemo.csproj in Visual Studio and press F5. From the command line:

    dotnet run --project BlazorDemo

Open the address it prints, then try these pages:

- /weather: the forecast service
- /user-hello: a service injected with @inject
- /log: a service injected with [Inject], which writes to the console window
- /settings: values from appsettings.json

GreetingService.cs is the starting point for the Activity.
