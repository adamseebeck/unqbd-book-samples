// What Is an Exception?
// The next five lines stop the program with an error. Remove their // marks to see it happen.
// {
//     int x = 10;
//     int y = 0;
//     int result = x / y; // This throws a DivideByZeroException
// }

// Using try and catch
try
{
    int x = 10;
    int y = 0;
    int result = x / y;
    Console.WriteLine(result);
}
catch (DivideByZeroException)
{
    Console.WriteLine("You cannot divide by zero.");
}

// Multiple Catch Blocks
try
{
    Console.Write("Enter a number: ");
    int value = int.Parse(Console.ReadLine() ?? "0");
    Console.WriteLine($"You entered {value}");
}
catch (FormatException)
{
    Console.WriteLine("That was not a valid number.");
}
catch (OverflowException)
{
    Console.WriteLine("The number was too large or too small.");
}
catch (Exception ex)
{
    Console.WriteLine($"Unexpected error: {ex.Message}");
}

// The finally Block
try
{
    Console.WriteLine("Opening resource...");
    throw new InvalidOperationException("Something went wrong.");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine(ex.Message);
}
finally
{
    Console.WriteLine("Cleaning up...");
}

// Throwing Exceptions
void CheckAge(int age)
{
    if (age < 0)
        throw new ArgumentOutOfRangeException(nameof(age), "Age cannot be negative.");
    Console.WriteLine($"Age is {age}");
}

CheckAge(30);

// Creating Custom Exceptions
try
{
    throw new InvalidScoreException("Score cannot exceed 100.");
}
catch (InvalidScoreException ex)
{
    Console.WriteLine(ex.Message);
}

class InvalidScoreException : Exception
{
    public InvalidScoreException(string message) : base(message) { }
}
