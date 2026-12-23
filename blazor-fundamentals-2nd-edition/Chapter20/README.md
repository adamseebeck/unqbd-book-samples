# Chapter 20: Progressive Web App

A Blazor WebAssembly app that can be installed and used offline, with the to-do list from the Full Example.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open MyBlazorPwa.csproj in Visual Studio and run it. From the command line:

    dotnet run --project MyBlazorPwa

Then open the address it prints and choose To-Do List in the menu. The tasks are kept in the browser (localStorage).

Offline support is switched off while you develop. To try it, publish the app:

    dotnet publish MyBlazorPwa -c Release

Put the contents of MyBlazorPwa/bin/Release/net10.0/publish/wwwroot on a web host that uses HTTPS, and open the home page of the site there. Wait a few seconds, then choose To-Do List in the menu.
