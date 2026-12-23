# Chapter 9: Authorization and Security Fundamentals

WebApp is the Full Example: a fallback policy, an age policy, document ownership and an admin-only endpoint. The classes from Steps 4 to 6 are included. The Full Example does not register the dynamic policy provider from Step 4 or map the controllers from Steps 5 and 7.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.

## How to run it

1. Create test tokens in the WebApp folder:

       dotnet user-jwts create --name alice
       dotnet user-jwts create --name bob
       dotnet user-jwts create --name dana --role Admin

2. Start the project from Visual Studio, or run `dotnet run --launch-profile https`. Restart it if it was already running, so that it picks up the signing key. It answers on https://localhost:7020.
3. Send a token in an Authorization header, after the word Bearer and a space, to /restricted-content or /api/documents/1.

What to expect:

- Alice can open /restricted-content and /api/documents/1.
- Bob is under 21 and does not own document 1, so he gets 403 from both. He owns document 2.
- Dana has the Admin role, so she can send DELETE /api/documents/1.
- Without a token, both addresses return 401. The address / is public.

The tokens work only in the Development environment on your own computer.
