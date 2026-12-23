namespace FirstVersion;

class Person
{
    public string Name = string.Empty;
    public int Age;

    public void Introduce()
    {
        Console.WriteLine($"Hi, my name is {Name} and I am {Age} years old.");
    }
}
