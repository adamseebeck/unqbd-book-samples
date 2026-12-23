# Chapter 17: Capstone: Hybrid Catalog App

A small catalog that combines static pages, a Server component and a WebAssembly chart. HybridCatalog is the server project. HybridCatalog.Client holds the chart, which runs in the browser.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open HybridCatalog.sln in Visual Studio, set HybridCatalog as the startup project and run it. From the command line:

    dotnet run --project HybridCatalog/HybridCatalog

Then open /catalog on the address it prints, and choose a product.

The chart uses Chart.js from a public web address, so it needs an internet connection.

The download also shows one way to do the Activity: an Add to Favorites button and a /favorites page. The favorites are kept in memory, are shared by every visitor, and are lost when the app stops.
