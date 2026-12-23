using System.ComponentModel.DataAnnotations;

namespace AdventureWorks.Core.Entities;

public class InventoryItem
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }

    [Timestamp] // Concurrency token
    public byte[] RowVersion { get; set; } = [];

    public void ReserveStock(int quantity) => DecreaseStock(quantity);

    public void IncreaseStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        Quantity = checked(Quantity + quantity);
    }

    public void DecreaseStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (quantity > Quantity)
            throw new InvalidOperationException("Not enough stock");

        Quantity -= quantity;
    }
}
