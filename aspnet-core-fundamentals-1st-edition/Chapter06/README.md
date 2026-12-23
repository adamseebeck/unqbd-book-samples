# Chapter 6: Razor Pages and Server-Side Rendering

One Razor Pages project with everything the chapter builds: the product list and edit page, the Admin area, the shopping cart component, the streaming page, and the order page from the Full Example.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open MyApp.Web/MyApp.Web.csproj in Visual Studio and run it. From the command line:

    dotnet run --project MyApp.Web

Pages to try:

- /Products, then select a product to edit or delete it
- /Products/Streaming
- /Orders/Details/1 (Pending, so it can be cancelled)
- /Orders/Details/2 (Completed; the Process Refund button needs a user in the Admin role)
- /Admin/Users

The two Cart links on the home page have no page yet. The chapter builds only the component.

## Before you use this code elsewhere

There is no sign-in. Anyone who can reach the application can edit products and open or cancel orders, and the Admin area is open too. Chapters 8 and 9 cover sign-in and authorization.

Products and orders are kept in memory and return to their starting values when the application restarts. The payment gateway accepts every refund and moves no money.
