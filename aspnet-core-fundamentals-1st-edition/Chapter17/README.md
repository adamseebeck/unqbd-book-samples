# Chapter 17: Performance Optimization and Benchmarking

Two projects:

- **Performance.Benchmarks**: the collection filtering benchmark from Step 1.
- **WebApp**: the pooled upload endpoint, the span-based CSV parser, the Kestrel limits, response compression, the source-generated JSON context, and the batch ingestion controller from the Full Example.

## What you need
- .NET 10 SDK, or Visual Studio 2026

## How to run it
- Benchmarks: in the Performance.Benchmarks folder, run `dotnet run -c Release`. This takes a few minutes. Close other programs first for steadier results.
- WebApp: open Chapter17.slnx in Visual Studio, start WebApp, and send the requests in WebApp.http. An environment variable such as `Kestrel__Limits__MaxRequestBodySize` replaces a limit from Program.cs at the next start.

The endpoints have no authorization. Add it (Chapter 9) before you expose them.
