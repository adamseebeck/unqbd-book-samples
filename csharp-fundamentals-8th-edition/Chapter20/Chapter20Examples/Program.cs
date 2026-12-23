using System.Text.Json;

// Working with Text Files
string path = "example.txt";
File.WriteAllText(path, "Hello from C# 14 and .NET 10!");

string content = File.ReadAllText(path);
Console.WriteLine(content);

// Using File Streams
using (FileStream stream = new FileStream("data.bin", FileMode.Create))
{
    byte[] bytes = { 1, 2, 3, 4, 5 };
    stream.Write(bytes, 0, bytes.Length);
}

using (FileStream stream = new FileStream("data.bin", FileMode.Open))
{
    byte[] buffer = new byte[5];
    stream.ReadExactly(buffer, 0, buffer.Length);
    Console.WriteLine(string.Join(", ", buffer));
}

// Appending to Files
File.AppendAllText("example.txt", "\nAppended line of text.");

// Working with JSON Serialization
var person = new Person { Name = "Maria", Age = 30 };
string json = JsonSerializer.Serialize(person);
File.WriteAllText("person.json", json);

string readJson = File.ReadAllText("person.json");
Person? restored = JsonSerializer.Deserialize<Person>(readJson);
Console.WriteLine($"Name: {restored?.Name}, Age: {restored?.Age}");

// Formatting JSON Output
var options = new JsonSerializerOptions { WriteIndented = true };
string formattedJson = JsonSerializer.Serialize(person, options);
File.WriteAllText("person_pretty.json", formattedJson);

// Error Handling in File Operations
try
{
    string text = File.ReadAllText("missing.txt");
}
catch (FileNotFoundException)
{
    Console.WriteLine("File not found.");
}
catch (UnauthorizedAccessException)
{
    Console.WriteLine("Access denied.");
}

class Person
{
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
}
