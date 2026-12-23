// Chapter 7: Methods and Parameters

Console.WriteLine("--- Defining a Method ---");
void SayHello()
{
    Console.WriteLine("Hello from a method!");
}

SayHello();
Console.WriteLine();

Console.WriteLine("--- Passing Parameters ---");
void GreetUser(string name)
{
    Console.WriteLine($"Hello, {name}!");
}

GreetUser("Maria");
GreetUser("David");
Console.WriteLine();

Console.WriteLine("--- Returning Values ---");
int Add(int a, int b)
{
    return a + b;
}

int sum = Add(3, 5);
Console.WriteLine($"The sum is {sum}");
Console.WriteLine();

Console.WriteLine("--- Optional and Named Parameters ---");
void DisplayMessage(string message = "Hello, world!")
{
    Console.WriteLine(message);
}

DisplayMessage();
DisplayMessage("Welcome back!");

void ShowInfo(string name, int age)
{
    Console.WriteLine($"{name} is {age} years old.");
}

ShowInfo(age: 30, name: "Adam");
Console.WriteLine();

Console.WriteLine("--- The return Keyword and Flow ---");
void CheckNumber(int number)
{
    if (number < 0)
    {
        Console.WriteLine("Negative numbers are not allowed.");
        return;
    }

    Console.WriteLine($"You entered {number}");
}

CheckNumber(-1);
CheckNumber(5);
Console.WriteLine();

Console.WriteLine("--- Local Functions ---");
void ProcessData()
{
    void Log(string message)
    {
        Console.WriteLine($"[LOG] {message}");
    }

    Log("Processing started");
    // Additional work here
    Log("Processing complete");
}

ProcessData();
Console.WriteLine();
