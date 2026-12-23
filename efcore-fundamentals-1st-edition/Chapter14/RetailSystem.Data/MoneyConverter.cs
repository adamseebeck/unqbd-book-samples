using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RetailSystem.Domain;

namespace RetailSystem.Data;

// WARNING: This converter assumes single-currency systems (USD).
// For multi-currency applications, store Amount and Currency separately instead.
public class MoneyConverter : ValueConverter<Money, decimal>
{
    public MoneyConverter()
        : base(
            money => money.Amount,
            amount => new Money(amount, "USD"))
    {
    }
}
