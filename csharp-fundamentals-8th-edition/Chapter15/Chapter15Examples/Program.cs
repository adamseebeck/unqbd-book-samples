// What Is LINQ?
int[] numbers = { 1, 2, 3, 4, 5, 6 };
var evenNumbers = numbers.Where(n => n % 2 == 0);

foreach (var n in evenNumbers)
{
    Console.WriteLine(n);
}

// Method Syntax
var result = numbers
    .Where(n => n > 3)
    .Select(n => n * 10)
    .OrderBy(n => n);

Console.WriteLine(string.Join(", ", result));

// Query Syntax
var queryResult =
    from n in numbers
    where n > 3
    orderby n
    select n * 10;

Console.WriteLine(string.Join(", ", queryResult));

// Filtering and Projection
string[] names = { "Anna", "Ben", "Clara", "David" };
var shortNames = names.Where(name => name.Length <= 4);
var upperNames = names.Select(name => name.ToUpper());

Console.WriteLine("Short names:");
foreach (var name in shortNames)
{
    Console.WriteLine(name);
}

Console.WriteLine("Uppercase names:");
foreach (var name in upperNames)
{
    Console.WriteLine(name);
}

// Sorting and Aggregation
int[] values = { 10, 4, 7, 2, 9 };

var sorted = values.OrderBy(v => v);
var max = values.Max();
var min = values.Min();
var average = values.Average();

Console.WriteLine($"Sorted: {string.Join(", ", sorted)}");
Console.WriteLine($"Max: {max}, Min: {min}, Average: {average}");

// Deferred Execution
var data = new List<int> { 1, 2, 3 };
var query = data.Where(x => x > 1); // Not executed yet

data.Add(4); // Modify the list
foreach (var item in query) // Query runs here
{
    Console.WriteLine(item);
}

// Combining Queries
var results = numbers
    .Where(n => n % 2 == 0)
    .Select(n => n * n)
    .OrderByDescending(n => n);

Console.WriteLine(string.Join(", ", results));
