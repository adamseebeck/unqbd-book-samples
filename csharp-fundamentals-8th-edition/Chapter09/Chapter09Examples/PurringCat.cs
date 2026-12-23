namespace PurringVersion;

class Cat : Animal
{
    public override void Speak()
    {
        base.Speak();
        Console.WriteLine($"{Name} softly purrs.");
    }
}
