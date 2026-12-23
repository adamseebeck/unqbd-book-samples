// Chapter 12: Generics
// The code that runs comes first. The classes are at the end of the file.

Console.WriteLine("--- Using Generic Collections ---");
List<string> names = new List<string>();
names.Add("Alice");
names.Add("Bob");
names.Add("Charlie");

foreach (var name in names)
{
    Console.WriteLine(name);
}
Console.WriteLine();

Console.WriteLine("--- Generic Methods ---");
void DisplayItem<T>(T item)
{
    Console.WriteLine($"Item: {item}");
}

DisplayItem(42);
DisplayItem("Hello");
DisplayItem(DateTime.Now);
Console.WriteLine();

Console.WriteLine("--- Generic Classes ---");
Box<int> numberBox = new Box<int>();
numberBox.Pack(123);
Console.WriteLine(numberBox.Unpack());

Box<string> wordBox = new Box<string>();
wordBox.Pack("Generics are powerful!");
Console.WriteLine(wordBox.Unpack());
Console.WriteLine();

Console.WriteLine("--- Type Constraints ---");
Repository<List<string>> repository = new Repository<List<string>>();
List<string> emptyList = repository.CreateInstance();
Console.WriteLine($"Items in the new list: {emptyList.Count}");

class Box<T>
{
    private T content = default!;

    public void Pack(T item)
    {
        content = item;
    }

    public T Unpack()
    {
        return content;
    }
}

class Repository<T> where T : new()
{
    public T CreateInstance()
    {
        return new T();
    }
}

class DataManager<T> where T : class, IDisposable, new()
{
    // T must be a reference type that implements IDisposable and has a parameterless constructor
}
