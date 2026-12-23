# Chapter 15: Deployment and Database Operations

The InventoryManagement solution from Chapter 13 with connection resiliency, Azure Key Vault, a deployment script and a GitHub Actions workflow. From this chapter on, the connection string is named DefaultConnection.

## What you need

- .NET 10 SDK
- SQL Server Express LocalDB (part of the Visual Studio "ASP.NET and web development" workload)
- Visual Studio 2026 (version 18.0 or later), or any editor and the command line
- Only for a real deployment: an Azure account, a GitHub repository, and the SqlServer PowerShell module for deploy/Deploy-Migrations.ps1

## How to run it on your own computer

1. Open InventoryManagement.slnx in Visual Studio.
2. In the Package Manager Console, choose InventoryManagement.Data as the default project and run Update-Database. If you created InventoryDev with your own migration, use another database name in appsettings.Development.json.
3. Run InventoryManagement.API and open /health.

To create the deployment script again, run this in this folder:

    dotnet tool install --global dotnet-ef --version 10.0.*
    dotnet ef migrations script --idempotent --project InventoryManagement.Data --startup-project InventoryManagement.API --output deploy/migrations.sql

## Before you deploy

- Change the vault address in InventoryManagement.API/appsettings.Production.json and store the connection string in the vault as ConnectionStrings--DefaultConnection.
- Create the three repository secrets that .github/workflows/deploy.yml uses (see below), and change its app-name.
- Add authentication and authorization. The API has no permission checks.

## The three repository secrets

Create them in GitHub under Settings, Secrets and variables, Actions.

- AZURE_CREDENTIALS: the JSON for a service principal. Create it with `az ad sp create-for-rbac` and its `--json-auth` option. Also pass `--role` and `--scopes`, because the command gives no role by itself: the SQL Security Manager role on the resource group of the database is enough for the firewall rule that sql-action creates.
- AZURE_SQL_CONNECTION_STRING: the connection string of a database user that may change the schema.
- AZURE_PUBLISH_PROFILE: the contents of the file you get from Download publish profile on the web app's Overview page. This only works when basic authentication is turned on for the app. For a Linux web app, first set the app setting WEBSITE_WEBDEPLOY_USE_SCM to true, then download the profile.

## Where to look

- InventoryManagement.API/Program.cs: the Full Example, together with the registrations from the earlier chapters
- InventoryManagement.API/CustomRetryStrategy.cs: the custom strategy from Step 2, not registered in Program.cs
- deploy: migrations.sql and Deploy-Migrations.ps1
- .github/workflows/deploy.yml: the pipeline from Step 5
