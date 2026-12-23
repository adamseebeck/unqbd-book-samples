using MyProject.Models;

namespace MyProject.Services;

public class GreetingService
{
    public void Greet(Person person)
    {
        Console.WriteLine($"Hello, {person.Name}!");
    }
}
