# Chapter 6: State and Cascading Values

The Full Example, a shopping cart that shares state through a service, and one page for each shorter example.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open BlazorDemo/BlazorDemo.csproj in Visual Studio and press F5. From the command line:

    dotnet run --project BlazorDemo

Open the address it prints, then try these pages:

- /shop: the shopping cart
- /click-counter: component-level state
- /timer: StateHasChanged from a timer
- /counter-one and /counter-two: one CounterService shared by two pages
- /theme: a cascading value
