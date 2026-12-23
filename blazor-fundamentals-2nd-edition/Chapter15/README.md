# Chapter 15: Performance Tuning

Two separate examples: BlazorDemo (virtualization, render control and streaming rendering) and LazyDemo (lazy loading of an assembly in WebAssembly).

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open BlazorDemo.csproj in Visual Studio and run it. From the command line:

    dotnet run --project BlazorDemo

Then open these pages on the address it prints:

- /products: the Full Example (5,000 products with Virtualize)
- /virtual: the smaller Virtualize example
- /render-control: ShouldRender, where the page updates on every fifth click
- /streaming: a page that shows its first part before its slow data is ready
- /product-listing: one way to do the Activity

For lazy loading, open LazyDemo.sln in the LazyDemo folder and set LazyDemo as the startup project, or run:

    dotnet run --project LazyDemo/LazyDemo

Then open /lazy. The browser downloads YourLargeAssembly only when you click the button. The Network tab of the browser's developer tools shows it.
