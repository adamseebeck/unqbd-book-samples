# Chapter 11: Security and Authentication in Blazor

Two projects. BlazorDemo is the Full Example, a simulated login that checks no password and is for practice only. IdentityDemo is the ASP.NET Core Identity project with pages protected by [Authorize] and AuthorizeView.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line

## How to run it

Open BlazorDemo/BlazorDemo.csproj in Visual Studio and press F5. From the command line:

    dotnet run --project BlazorDemo

Open the address it prints, then try these pages:

- /login: log in with any name
- /secure: content shown only after login

## IdentityDemo

    dotnet run --project IdentityDemo

1. Select Register and create an account. The first time, a database error page appears. Click Apply Migrations and refresh the page.
2. Click the confirmation link, then log in.
3. Open /members, which needs a login, and /admin, which needs the Admin role.
4. To give your account the Admin role, put its email address in AdminEmail in IdentityDemo/appsettings.Development.json. Restart the app, log out and log in again.
5. Log out and try /members, /admin and the home page again. The protected content is no longer shown.

The accounts are stored in a SQLite file, Data/app.db, that the app creates. The code that reads AdminEmail comes right after builder.Build() in Program.cs and runs only in development.

The account pages come unchanged from the .NET project template. Before you use them on a live site, connect a real email sender in place of IdentityNoOpEmailSender, set lockoutOnFailure to true in Login.razor so repeated wrong passwords lock the account, and show the same message for known and unknown email addresses in RegisterConfirmation.razor and ResetPassword.razor.
