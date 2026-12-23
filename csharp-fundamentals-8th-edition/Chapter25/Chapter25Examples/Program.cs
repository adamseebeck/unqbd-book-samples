// Null-Conditional Assignment (?.)
// The longer way, before C# 14:
// if (customer != null)
// {
//     customer.Name = "Maria";
// }

Customer? customer = new Customer();
customer?.Name = "Maria";
Console.WriteLine(customer?.Name); // Output: Maria

customer = null;
customer?.Name = "Ben"; // Nothing happens, and there is no error

// Using ??= for Null-Coalescing Assignment
string? name = null;
name ??= "Guest";
Console.WriteLine(name); // Output: Guest

// nameof with Unbound Generics
Console.WriteLine(nameof(Dictionary<,>));

// Target-Typed new()
List<string> names = new();
Dictionary<int, string> users = new();

// Pattern Matching
int score = 85;

string result = score switch
{
    < 60 => "Fail",
    >= 60 and < 90 => "Pass",
    >= 90 => "Excellent"
};

Console.WriteLine(result);

// Simpler Default Values
DateTime date = default;
string message = default!;

Console.WriteLine(date);
Console.WriteLine(message == null); // True

class Customer
{
    public string Name { get; set; } = string.Empty;
}
