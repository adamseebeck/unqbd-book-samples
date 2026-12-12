# Maintainer checks

This folder is for the people who maintain the companion code. Readers do not need it.

## Launch recheck (November 10, 2026)

Install the released .NET 11 SDK (11.0.100). From the repository root run:

```bash
dotnet run .maintainers/verify-launch.cs
```

The script:

1. Builds every project and every solution in every book folder.
2. Runs every test project. Microsoft.Testing.Platform projects run with `dotnet run --project`; the others run with `dotnet test`.
3. Checks that each `mcr.microsoft.com/dotnet/...:11.0-resolute*` tag used by the samples, plus the four base `11.0-resolute` tags, resolves and reports a released 11.0 version rather than a preview or release candidate.
4. Prints a pass/fail table per book, an image table and a list of failures with log paths. The exit code is 0 only when everything passes.

Each project builds from its own folder, so the nearest global.json is honored, exactly as a reader would build it. MAUI projects and solutions use the same target framework. The default is Windows on Windows and Android elsewhere. Install the workload for that target, or the tool reports those builds as skipped. The Blazor Chapter 2 activity start deliberately pins SDK 11.0.999 and is expected to fail SDK resolution. The Blazor `ActivityInvestigations/ChapterNN/Tests` projects are fragments that only build after `create_copy.py` places them beside a checkpoint, so they are skipped; the same tests run from `ActivityStarts`.

Useful options (put them after `--`):

```bash
dotnet run .maintainers/verify-launch.cs -- --books efcore,blazor
```

```bash
dotnet run .maintainers/verify-launch.cs -- --images-only
```

Select Android explicitly when running on Windows with the Android SDK and MAUI workload installed:

```bash
dotnet run .maintainers/verify-launch.cs -- --books maui --maui-target android --skip-images
```

`--root <dir>` verifies another copy, `--parallel <n>` sets concurrency, `--skip-images` skips the image check and `--logs <dir>` sets the log folder.

Each prefix passed to `--books` must match at least one folder in the selected checkout. Choose one of `--images-only` and `--skip-images` when limiting the checks. The runner exits with code 2 for invalid selections.

The deliberately broken Blazor SDK pin counts as expected when the .NET host reports that it could not resolve the pinned SDK.

Blazor's `ActivityStarts` copies are unsolved on purpose, so their exercise tests failing is reported as expected. The EF Core Retail tests (Chapters 12 to 16 and Activity 12) and the APIs Chapter 16 tests need SQL Server Express LocalDB, so run the check on Windows with LocalDB installed; elsewhere they show up as failures with their log path.
