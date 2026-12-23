// Querying In-Memory Data
List<int> numbers = new() { 3, 9, 2, 7, 6, 1 };

var evenNumbers = numbers
    .Where(n => n % 2 == 0)
    .OrderBy(n => n);

foreach (int n in evenNumbers)
{
    Console.WriteLine(n);
}

// Selecting and Transforming Data
string[] names = { "Maria", "Ben", "Lila" };

var greetings = names.Select(name => $"Hello, {name}!");

foreach (string message in greetings)
{
    Console.WriteLine(message);
}

// Grouping Data
string[] animals = { "Dog", "Cat", "Deer", "Cow", "Dolphin" };

var groups = animals.GroupBy(a => a[0]);

foreach (var group in groups)
{
    Console.WriteLine($"Starts with '{group.Key}': {string.Join(", ", group)}");
}

// Aggregating Data
int[] scores = { 85, 92, 78, 90, 88 };

int total = scores.Sum();
double average = scores.Average();
int highest = scores.Max();
int lowest = scores.Min();

Console.WriteLine($"Total: {total}, Average: {average}, Max: {highest}, Min: {lowest}");

// Combining Queries
var topScores = scores
    .Where(s => s >= 85)
    .OrderByDescending(s => s)
    .Select(s => $"High score: {s}");

foreach (var result in topScores)
{
    Console.WriteLine(result);
}

// Deferred Execution
List<int> values = new() { 1, 2, 3 };
var query = values.Where(v => v > 1);

values.Add(4);

foreach (var v in query)
{
    Console.WriteLine(v);
}
