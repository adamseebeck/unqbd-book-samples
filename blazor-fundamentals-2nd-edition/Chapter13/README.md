# Chapter 13: Advanced Components

RenderFragment templates, @ref, EventCallback, error handling and a reusable modal dialog.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open BlazorDemo.csproj in Visual Studio and run it. From the command line:

    dotnet run --project BlazorDemo

Then open these pages on the address it prints:

- /advanced: the alert, card, counter, notification and error examples
- /modal: the Full Example (a reusable modal dialog)
- /notifications: one way to do the Activity

ProblematicComponent fails on purpose, so that you can see what ErrorBoundary shows. LoggingErrorBoundary also writes the error to the console.
