// Understanding Tasks
Task<int> calculation = Task.Run(() =>
{
    int total = 0;
    for (int i = 1; i <= 5; i++)
    {
        total += i;
        Thread.Sleep(500);
    }
    return total;
});

Console.WriteLine("Working...");
int result = calculation.Result;
Console.WriteLine($"Result: {result}");

// Using async and await
async Task DownloadMessageAsync()
{
    Console.WriteLine("Starting download...");
    await Task.Delay(2000); // Simulates a 2-second delay
    Console.WriteLine("Download complete!");
}

await DownloadMessageAsync();
Console.WriteLine("All done!");

// Returning Values from Async Methods
async Task<int> GetDataAsync()
{
    await Task.Delay(1000);
    return 42;
}

int value = await GetDataAsync();
Console.WriteLine($"The answer is {value}");

// Handling Exceptions
async Task SafeOperationAsync()
{
    try
    {
        await Task.Delay(500);
        throw new InvalidOperationException("Something went wrong");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

await SafeOperationAsync();

// Running Multiple Tasks at Once
Task<int> t1 = GetDataAsync();
Task<int> t2 = GetDataAsync();
Task<int> t3 = GetDataAsync();

int[] results = await Task.WhenAll(t1, t2, t3);
Console.WriteLine($"Sum: {results.Sum()}");
