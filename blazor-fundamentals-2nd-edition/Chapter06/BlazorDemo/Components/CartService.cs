public class CartService
{
    public List<string> Items { get; } = new();

    public event Action? CartUpdated;

    public void AddItem(string item)
    {
        Items.Add(item);
        CartUpdated?.Invoke();
    }

    public void RemoveItem(string item)
    {
        Items.Remove(item);
        CartUpdated?.Invoke();
    }

    public void ClearCart()
    {
        Items.Clear();
        CartUpdated?.Invoke();
    }
}
