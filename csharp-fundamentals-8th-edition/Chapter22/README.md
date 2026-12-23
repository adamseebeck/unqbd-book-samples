# Chapter 22: EF Core Mini Module

Chapter22Examples stores students in a SQLite database with EF Core 10. SchoolContext.cs holds the model and the database context. Program.cs creates the database, then adds, reads, queries, updates and deletes students.

## What you need

The .NET 10 SDK, or Visual Studio 2026 (version 18.0 or later) with the .NET desktop development workload.

## How to run it

Open Chapter22Examples/Chapter22Examples.csproj in Visual Studio and press Ctrl+F5, or run this in the Chapter22Examples folder:

    dotnet run

The first build downloads the EF Core packages. The program creates school.db in the folder it runs from and adds the students again on each run, so delete that file to start over.

To try migrations instead, remove the EnsureCreated() line, delete school.db and follow the Migrations Overview section of the chapter.
