# Chapter 8: Authentication and Identity

LibraryAuth is the Full Example: cookie sign-in for pages, JWT Bearer tokens for the API, lockout, and refresh tokens that are stored as hashes.

## What you need

- The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.
- SQL Server LocalDB.

## How to run it

1. Open LibraryAuth/LibraryAuth.csproj in Visual Studio. Right-click the project, select Manage User Secrets, and add a value named "Jwt:Key" with at least 32 random characters. Or run this in the LibraryAuth folder, with your own value:

       dotnet user-secrets init
       dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>"

2. Open the Package Manager Console and run `Update-Database`. The InitialCreate migration is already in the project. From a command line, run `dotnet ef database update` in the project folder (this needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`).
3. Start the project with its https profile. It answers on https://localhost:7019.

Create an account by sending email, password (12 characters or more) and fullName as JSON to POST /api/auth/register. Then sign in at /Account/Login and open /Dashboard, or send email and password to POST /api/auth/login to get tokens for the API.
