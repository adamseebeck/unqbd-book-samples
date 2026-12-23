public abstract class PaymentInfo
{
    public string Type { get; set; } = string.Empty;
}

// For the binding example only. In a real application, use the payment
// provider's own card fields, so card numbers never reach your server.
public class CreditCardInfo : PaymentInfo
{
    public string CardNumber { get; set; } = string.Empty;
    public string Expiry { get; set; } = string.Empty;
}

public class BankTransferInfo : PaymentInfo
{
    public string AccountNumber { get; set; } = string.Empty;
    public string RoutingNumber { get; set; } = string.Empty;
}

public class PaymentInfoModelBinder : IModelBinder
{
    public async Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var typeResult = bindingContext.ValueProvider.GetValue(
            ModelNames.CreatePropertyModelName(bindingContext.ModelName, "Type"));
        PaymentInfo? instance = typeResult.FirstValue switch
        {
            "credit" => new CreditCardInfo(),
            "bank" => new BankTransferInfo(),
            _ => null
        };

        if (instance == null)
        {
            bindingContext.ModelState.AddModelError(bindingContext.ModelName, "Invalid payment type");
            return;
        }

        // Create new context for the concrete type
        var services = bindingContext.HttpContext.RequestServices;
        var metadata = services.GetRequiredService<IModelMetadataProvider>()
            .GetMetadataForType(instance.GetType());
        var concreteContext = DefaultModelBindingContext.CreateBindingContext(
            bindingContext.ActionContext, bindingContext.ValueProvider,
            metadata, bindingInfo: null, bindingContext.ModelName);

        // Bind to the concrete type
        var binder = services.GetRequiredService<IModelBinderFactory>().CreateBinder(
            new ModelBinderFactoryContext { Metadata = metadata, CacheToken = metadata });
        await binder.BindModelAsync(concreteContext);

        // Hand the bound object back and validate it as its concrete type
        bindingContext.Result = concreteContext.Result;
        if (concreteContext.Result.IsModelSet)
        {
            bindingContext.ValidationState[concreteContext.Result.Model!] =
                new ValidationStateEntry { Metadata = metadata };
        }
    }
}
