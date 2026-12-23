// Creating an Extension Method
string word = "Hello";
Console.WriteLine(word.IsCapitalized()); // True

// Extension Properties in C# 14
DateTime today = DateTime.Today;
Console.WriteLine($"Days until weekend: {today.DaysUntilWeekend}");

// Static Extension Members
double result = Math.Square(5);
Console.WriteLine(result); // 25
