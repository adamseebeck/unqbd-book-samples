public class PaymentInfoModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context.Metadata.ModelType == typeof(PaymentInfo))
        {
            return new BinderTypeModelBinder(typeof(PaymentInfoModelBinder));
        }
        return null;
    }
}
