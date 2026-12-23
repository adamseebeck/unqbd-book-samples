# Chapter 3: First Run and Debugging Essentials

The Blazor Web App template with the options used in the chapter: interactive render mode Server, per page.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open BlazorDemo/BlazorDemo.csproj in Visual Studio and press F5. From the command line:

    dotnet run --project BlazorDemo

Open the address it prints, then try these pages:

- /: a static page
- /counter: an interactive page
- /weather: streaming rendering with random data
