using AdventureWorks.Core.Interfaces;
using AdventureWorks.Core.Models;

namespace AdventureWorks.Infrastructure.Services;

// Stand-ins for the external systems. Replace them with typed HTTP clients (Chapter 12).
public class InventoryService : IInventoryService
{
    public Task<bool> CheckAvailabilityAsync(int productId, int quantity) =>
        Task.FromResult(quantity <= 50);
}

public class PaymentService : IPaymentService
{
    public Task<PaymentResult> ProcessAsync(decimal amount) =>
        Task.FromResult(PaymentResult.Accepted);
}
