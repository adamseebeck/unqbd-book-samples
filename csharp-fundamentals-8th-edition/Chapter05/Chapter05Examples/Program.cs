// Chapter 5: Decisions and Patterns
// Each example is inside its own braces { }, so the same variable names can be used again.

Console.WriteLine("--- if, else if, and else ---");
{
    int temperature = 75;

    if (temperature > 80)
    {
        Console.WriteLine("It’s a hot day.");
    }

    if (temperature > 80)
    {
        Console.WriteLine("It’s a hot day.");
    }
    else if (temperature < 60)
    {
        Console.WriteLine("It’s a cool day.");
    }
    else
    {
        Console.WriteLine("It’s a comfortable day.");
    }
}
Console.WriteLine();

Console.WriteLine("--- Using Logical Operators ---");
{
    bool isSunny = true;
    int temperature = 72;

    if (isSunny && temperature > 70)
    {
        Console.WriteLine("Perfect day for the beach!");
    }
}
Console.WriteLine();

Console.WriteLine("--- Simplifying Decisions with switch ---");
{
    Console.Write("Enter a number between 1 and 3: ");
    int choice = int.Parse(Console.ReadLine() ?? "0");

    switch (choice)
    {
        case 1:
            Console.WriteLine("You chose one.");
            break;
        case 2:
            Console.WriteLine("You chose two.");
            break;
        case 3:
            Console.WriteLine("You chose three.");
            break;
        default:
            Console.WriteLine("That’s not a valid choice.");
            break;
    }
}
Console.WriteLine();

Console.WriteLine("--- Modern Pattern Matching ---");
{
    object input = "Hello";

    if (input is string text)
    {
        Console.WriteLine($"The string has {text.Length} characters.");
    }
}
Console.WriteLine();

Console.WriteLine("--- The switch Expression ---");
{
    int number = 2;

    string message = number switch
    {
        1 => "One",
        2 => "Two",
        3 => "Three",
        _ => "Unknown"
    };

    Console.WriteLine(message);
}
Console.WriteLine();
