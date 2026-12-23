public class MoneyModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueProvider = bindingContext.ValueProvider;
        var amountValue = valueProvider.GetValue(bindingContext.ModelName + ".Amount");
        var currencyValue = valueProvider.GetValue(bindingContext.ModelName + ".Currency");

        if (amountValue.FirstValue != null && currencyValue.FirstValue != null)
        {
            // A number box always sends 12.50, whatever the server's settings
            if (decimal.TryParse(amountValue.FirstValue,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var amount))
            {
                try
                {
                    var money = new Money(amount, currencyValue.FirstValue);
                    bindingContext.Result = ModelBindingResult.Success(money);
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
                    bindingContext.ModelName, "Invalid amount format");
            }
        }

        return Task.CompletedTask;
    }
}
