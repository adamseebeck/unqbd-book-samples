// Chapter 13: Collections

Console.WriteLine("--- Working with Arrays ---");
int[] numbers = { 1, 2, 3, 4, 5 };
Console.WriteLine(numbers[0]); // Prints 1

foreach (int number in numbers)
{
    Console.WriteLine(number);
}
Console.WriteLine();

Console.WriteLine("--- Using Lists ---");
List<string> names = new List<string>();
names.Add("Alice");
names.Add("Bob");
names.Add("Charlie");

foreach (var name in names)
{
    Console.WriteLine(name);
}

names.Remove("Bob");
Console.WriteLine($"Count: {names.Count}");
Console.WriteLine();

Console.WriteLine("--- Using Dictionaries ---");
Dictionary<string, string> capitals = new Dictionary<string, string>();
capitals["France"] = "Paris";
capitals["Japan"] = "Tokyo";

Console.WriteLine(capitals["France"]); // Paris

if (capitals.ContainsKey("Japan"))
{
    Console.WriteLine("Japan’s capital is " + capitals["Japan"]);
}
Console.WriteLine();

Console.WriteLine("--- Using Queues ---");
Queue<string> tasks = new Queue<string>();
tasks.Enqueue("Clean");
tasks.Enqueue("Cook");
tasks.Enqueue("Shop");

Console.WriteLine(tasks.Dequeue()); // Clean
Console.WriteLine();

Console.WriteLine("--- Using Stacks ---");
Stack<string> history = new Stack<string>();
history.Push("Page 1");
history.Push("Page 2");
history.Push("Page 3");

Console.WriteLine(history.Pop()); // Page 3
