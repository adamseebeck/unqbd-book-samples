using System.Diagnostics;

// Using Parallel.For
Parallel.For(0, 5, i =>
{
    Console.WriteLine($"Iteration {i} on thread {Thread.CurrentThread.ManagedThreadId}");
});

// Using Parallel.ForEach
string[] items = { "A", "B", "C", "D", "E" };

Parallel.ForEach(items, item =>
{
    Console.WriteLine($"Processing {item} on thread {Thread.CurrentThread.ManagedThreadId}");
});

// Using PLINQ (Parallel LINQ)
var numbers = Enumerable.Range(1, 20);

var squares = numbers
    .AsParallel()
    .Select(n => n * n)
    .ToList();

Console.WriteLine(string.Join(", ", squares));

// Controlling Parallel Options
ParallelOptions options = new ParallelOptions { MaxDegreeOfParallelism = 2 };

Parallel.For(0, 5, options, i =>
{
    Console.WriteLine($"Running {i} with two threads max.");
});

// Measuring Performance
var watch = Stopwatch.StartNew();

Parallel.For(0, 1000000, i =>
{
    double result = Math.Sqrt(i);
});

watch.Stop();
Console.WriteLine($"Parallel execution time: {watch.ElapsedMilliseconds} ms");
