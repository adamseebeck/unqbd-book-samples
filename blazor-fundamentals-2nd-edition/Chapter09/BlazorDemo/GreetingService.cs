public class GreetingService
{
    public string GetGreeting(string name, string prefix = "Hello")
    {
        return $"{prefix}, {name}!";
    }
}
