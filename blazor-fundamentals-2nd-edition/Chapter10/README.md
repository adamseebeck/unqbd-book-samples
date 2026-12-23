# Chapter 10: Working with APIs using HttpClient

The Full Example, a user list from a public test API, and one page for each shorter example.

## What you need

- .NET 10 SDK
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line
- An internet connection, because the pages call jsonplaceholder.typicode.com, a free test API

## How to run it

Open BlazorDemo/BlazorDemo.csproj in Visual Studio and press F5. From the command line:

    dotnet run --project BlazorDemo

Open the address it prints, then try these pages:

- /users: the user list
- /fetch-users: GetFromJsonAsync
- /add-user: PostAsJsonAsync (the test API does not store the user)
- /error-handling: checking the response
- /typed-client: a typed client with a Polly retry policy
- /minimal-api: a call to the app's own Minimal API
