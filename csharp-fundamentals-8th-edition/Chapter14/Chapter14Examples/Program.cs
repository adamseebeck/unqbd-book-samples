// Understanding Delegates
void ShowMessage(string text)
{
    Console.WriteLine(text);
}

MessageHandler handler = ShowMessage;
handler("Hello from a delegate!");

// Built-In Delegates
Action<string> log = message => Console.WriteLine($"Log: {message}");
Func<int, int> square = x => x * x;
Predicate<int> isEven = x => x % 2 == 0;

log("Delegates make code flexible!");
Console.WriteLine(square(4));
Console.WriteLine(isEven(10));

// Lambda Expressions
// Traditional method
int Add(int a, int b) => a + b;

// Lambda assigned to a Func delegate
Func<int, int, int> add = (a, b) => a + b;

Console.WriteLine(add(5, 7)); // 12

Console.WriteLine(Add(5, 7));

Func<int, int, int> multiply = (a, b) =>
{
    int result = a * b;
    return result;
};

Console.WriteLine(multiply(3, 4));

// Events and Event Handling
Alarm alarm = new Alarm();
alarm.OnRing += () => Console.WriteLine("Wake up!");
alarm.Ring();

// Unsubscribing from Events
Action listener = () => Console.WriteLine("Handled!");
alarm.OnRing += listener;
alarm.OnRing -= listener;

// Types go below the statements that run
delegate void MessageHandler(string message);

class Alarm
{
    public event Action? OnRing;

    public void Ring()
    {
        Console.WriteLine("Alarm ringing!");
        OnRing?.Invoke();
    }
}
