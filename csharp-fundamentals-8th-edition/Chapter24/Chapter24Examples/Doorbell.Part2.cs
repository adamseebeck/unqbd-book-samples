// File: Doorbell.Part2.cs
public partial class Doorbell
{
    private Action? listeners;

    public partial event Action? Rang
    {
        add
        {
            Console.WriteLine("New subscriber.");
            listeners += value;
        }
        remove
        {
            listeners -= value;
        }
    }

    public void Press() => listeners?.Invoke();
}
