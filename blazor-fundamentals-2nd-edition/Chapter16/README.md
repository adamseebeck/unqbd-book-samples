# Chapter 16: Unified Blazor and Server-Side Rendering

One app with static, Server, WebAssembly and Auto components. UnifiedDemo is the server project. UnifiedDemo.Client holds the components that run in the browser.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open UnifiedDemo.sln in Visual Studio, set UnifiedDemo as the startup project and run it. From the command line:

    dotnet run --project UnifiedDemo/UnifiedDemo

Then open these pages on the address it prints:

- / : the interactive home page, with weather data that is fetched once and handed to the browser
- /about: a static page
- /dashboard: one static, one Server and one WebAssembly component
- /hybrid-demo: the Full Example
- /hybrid-page: one way to do the Activity, with links that switch the chart between Server and WebAssembly

BaseAddress in UnifiedDemo/appsettings.json must be the http address in UnifiedDemo/Properties/launchSettings.json. They match in this download. If you change one, change the other.
