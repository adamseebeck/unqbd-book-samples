# Chapter 7: Forms, Model Binding, and Validation

- FormsDemo is the project from the steps.
- OrderEntry is the Full Example: an order form with line items, a money value, a file upload and a details page.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the ASP.NET and web development workload.

## How to run them

Open a project in Visual Studio and press F5, or run this in its folder:

    dotnet run --launch-profile https

OrderEntry answers on https://localhost:7018. Open /Orders/Create.

FormsDemo answers on https://localhost:7017. Open one of these pages:

- /CreateOrder (Steps 1 and 4; the classes from Steps 2, 3, and 5 are in the Binding and Validation folders)
- /AjaxOrder (Step 6)
- /DocumentUpload (Step 7)
- /Cart (Step 8)
- /Payment (Step 9)
- /DebugForm (Step 11)

The POST endpoint /api/orders/checked (Step 10) treats customer 999 as suspended. OrderEntry keeps orders in memory, so they are lost when the application stops.

Neither project has a sign-in, so do not put them on a public server as they are. Chapters 8 and 9 add one. Uploaded files are saved in the uploads folder of each project, outside wwwroot.
