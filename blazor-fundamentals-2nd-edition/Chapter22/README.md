# Chapter 22: Logging, Monitoring, and Diagnostics

Logging from a component and from a service, with Application Insights and a custom event.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open BlazorDemo.csproj in Visual Studio and run it. From the command line:

    dotnet run --project BlazorDemo

Then open /diagnostics on the address it prints and use the buttons. The log messages appear in the console, or in the Output window in Visual Studio.

- Simulate Error writes an error with its exception.
- Load Data writes a Debug message. To see it, change Default to Debug in appsettings.Development.json.
- Sign In sends a custom event to Application Insights.

The value in appsettings.json is a placeholder, so nothing reaches Azure until you use your own connection string. Put the real one in user secrets, not in this file. If you do not have Azure, you can remove the AddApplicationInsightsTelemetry line in Program.cs together with SignInButton.razor and its tag in Diagnostics.razor.
