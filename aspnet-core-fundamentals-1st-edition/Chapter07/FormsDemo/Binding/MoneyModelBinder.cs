public class MoneyModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        if (bindingContext == null) throw new ArgumentNullException(nameof(bindingContext));

        var valueProvider = bindingContext.ValueProvider;

        // Try form-encoded: Amount=100&Currency=USD
        var amountResult = valueProvider.GetValue(
            ModelNames.CreatePropertyModelName(bindingContext.ModelName, "Amount"));
        var currencyResult = valueProvider.GetValue(
            ModelNames.CreatePropertyModelName(bindingContext.ModelName, "Currency"));

        if (amountResult != ValueProviderResult.None && currencyResult != ValueProviderResult.None)
        {
            // Forms use the server's number format, query strings always 12.50.
            // Float allows no thousands separator, so 12,50 never becomes 1250.
            if (decimal.TryParse(amountResult.FirstValue,
                    System.Globalization.NumberStyles.Float,
                    amountResult.Culture, out var amount) &&
                !string.IsNullOrEmpty(currencyResult.FirstValue))
            {
                try
                {
                    bindingContext.Result = ModelBindingResult.Success(
                        new Money(amount, currencyResult.FirstValue));
                }
                catch (ArgumentException ex)
                {
                    bindingContext.ModelState.AddModelError(
                        bindingContext.ModelName, ex.Message);
                }
            }
            else
            {
                bindingContext.ModelState.AddModelError(
                    bindingContext.ModelName, "Enter a valid amount and currency");
            }
        }
        else
        {
            // Try single value format: "100 USD"
            var singleValue = valueProvider.GetValue(bindingContext.ModelName);
            if (singleValue != ValueProviderResult.None &&
                TryParseMoney(singleValue.FirstValue, singleValue.Culture, out var money))
            {
                bindingContext.Result = ModelBindingResult.Success(money);
            }
            else if (singleValue != ValueProviderResult.None)
            {
                bindingContext.ModelState.AddModelError(
                    bindingContext.ModelName, "Enter an amount and currency, such as 100 USD");
            }
        }

        return Task.CompletedTask;
    }

    private static bool TryParseMoney(
        string? input, IFormatProvider culture, out Money money)
    {
        money = null!;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2 && decimal.TryParse(parts[0],
                System.Globalization.NumberStyles.Float, culture, out var amt))
        {
            try
            {
                money = new Money(amt, parts[1]);
                return true;
            }
            catch { /* Invalid construction */ }
        }
        return false;
    }
}
