// Chapter 10: Records and Structs
// Each example is inside its own braces { }, so the same variable names can be used again.
// The records and the struct are at the end of the file.

Console.WriteLine("--- Introducing Records ---");
{
    var book1 = new Book("Clean Code", "Robert C. Martin", 39.99);
    Console.WriteLine($"{book1.Title} by {book1.Author}");
}
Console.WriteLine();

Console.WriteLine("--- Value Equality ---");
{
    var book1 = new Book("Clean Code", "Robert C. Martin", 39.99);
    var book2 = new Book("Clean Code", "Robert C. Martin", 39.99);

    Console.WriteLine(book1 == book2); // True
}
Console.WriteLine();

Console.WriteLine("--- Immutability ---");
{
    var student = new Student { Name = "Maria", Grade = 10 };
    // student.Grade = 11; // Not allowed
    Console.WriteLine(student);
}
Console.WriteLine();

Console.WriteLine("--- Copying Records with with Expressions ---");
{
    var book1 = new Book("Clean Code", "Robert C. Martin", 39.99);
    var book2 = book1 with { Price = 34.99 };

    Console.WriteLine(book2.Price); // 34.99
}
Console.WriteLine();

Console.WriteLine("--- Understanding Structs ---");
{
    Point p1 = new Point { X = 5, Y = 10 };
    Point p2 = p1;
    p2.X = 20;

    p1.Display(); // (5, 10)
    p2.Display(); // (20, 10)
}

public record Book(string Title, string Author, double Price);

public record Student
{
    public string Name { get; init; } = string.Empty;
    public int Grade { get; init; }
}

public struct Point
{
    public int X;
    public int Y;

    public void Display()
    {
        Console.WriteLine($"({X}, {Y})");
    }
}
