namespace AdventureWorks.Core.Entities;

public class Customer
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty; // The signed-in user's ID
    public string Name { get; set; } = string.Empty;
    public List<Order> Orders { get; set; } = [];
}
