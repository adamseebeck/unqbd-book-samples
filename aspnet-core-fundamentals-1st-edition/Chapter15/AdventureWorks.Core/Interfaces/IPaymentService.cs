using AdventureWorks.Core.Models;

namespace AdventureWorks.Core.Interfaces;

public interface IPaymentService
{
    Task<PaymentResult> ProcessAsync(decimal amount);
}
