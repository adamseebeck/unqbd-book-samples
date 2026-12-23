namespace HybridCatalog;

// Registered with AddSingleton, so this one list is shared by every visitor.
// A real app would store favorites per user in a database.
public class FavoritesService
{
    private readonly object gate = new();
    private readonly List<string> names = [];

    public IReadOnlyList<string> All
    {
        get { lock (gate) { return names.ToList(); } }
    }

    public event Action? Changed;

    public void Add(string name)
    {
        lock (gate)
        {
            if (names.Contains(name)) return;
            names.Add(name);
        }

        Changed?.Invoke();
    }
}
