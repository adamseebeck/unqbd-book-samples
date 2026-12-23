// Chapter 4: Language Building Blocks
// Each example is inside its own braces { }, so the same variable names can be used again.

Console.WriteLine("--- Declaring and Initializing Variables ---");
{
    int age = 30;
    string firstName = "Maria";
    bool isStudent = true;
    Console.WriteLine($"{firstName}, {age}, student: {isStudent}");
}
Console.WriteLine();

Console.WriteLine("--- Using Type Inference with var ---");
{
    var city = "Orlando";
    var temperature = 82.5;
    Console.WriteLine($"{city}: {temperature}");
}
Console.WriteLine();

Console.WriteLine("--- Constants ---");
{
    const double Pi = 3.14159;
    Console.WriteLine(Pi);
}
Console.WriteLine();

Console.WriteLine("--- Combining Values and Operators ---");
{
    string name = "Maria";
    int age = 30;
    Console.WriteLine(name + " is " + age + " years old.");
    Console.WriteLine($"{name} is {age} years old.");
}
Console.WriteLine();

Console.WriteLine("--- Naming Conventions ---");
{
    int myNumber = 10;
    Console.WriteLine(myNumber);
}
Console.WriteLine();

Console.WriteLine("--- Putting It All Together ---");
{
    const double SalesTax = 0.07;
    var price = 20.0;
    var total = price + (price * SalesTax);

    Console.WriteLine($"Price: {price:C}");
    Console.WriteLine($"Total with tax: {total:C}");
}
Console.WriteLine();
