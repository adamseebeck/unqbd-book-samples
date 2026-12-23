// Chapter 6: Loops and Iteration
// Each example is inside its own braces { }, so the same variable names can be used again.
// The infinite loop example is left out, because it never ends.

Console.WriteLine("--- The for Loop ---");
{
    for (int i = 1; i <= 5; i++)
    {
        Console.WriteLine($"Count: {i}");
    }
}
Console.WriteLine();

Console.WriteLine("--- The while Loop ---");
{
    int count = 1;

    while (count <= 5)
    {
        Console.WriteLine($"Count: {count}");
        count++;
    }
}
Console.WriteLine();

Console.WriteLine("--- The do...while Loop ---");
{
    string? input;
    do
    {
        Console.Write("Enter any number except 0: ");
        input = Console.ReadLine();
    }
    while (input == "0" || string.IsNullOrWhiteSpace(input));
}
Console.WriteLine();

Console.WriteLine("--- The foreach Loop ---");
{
    string[] colors = { "red", "green", "blue" };

    foreach (string color in colors)
    {
        Console.WriteLine($"Color: {color}");
    }
}
Console.WriteLine();

Console.WriteLine("--- Using break and continue ---");
{
    for (int i = 1; i <= 10; i++)
    {
        if (i == 5)
            continue; // Skip the number 5
        if (i == 8)
            break; // Stop when i reaches 8
        Console.WriteLine(i);
    }
}
Console.WriteLine();

Console.WriteLine("--- Nested Loops ---");
{
    for (int row = 1; row <= 3; row++)
    {
        for (int col = 1; col <= 2; col++)
        {
            Console.WriteLine($"Row {row}, Column {col}");
        }
    }
}
Console.WriteLine();
