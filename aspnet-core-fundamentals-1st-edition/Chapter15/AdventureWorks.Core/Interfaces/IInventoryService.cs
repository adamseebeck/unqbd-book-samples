namespace AdventureWorks.Core.Interfaces;

public interface IInventoryService
{
    Task<bool> CheckAvailabilityAsync(int productId, int quantity);
}
