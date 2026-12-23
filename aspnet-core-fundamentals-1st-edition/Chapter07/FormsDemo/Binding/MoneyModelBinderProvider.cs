public class MoneyModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context.Metadata.ModelType == typeof(Money))
        {
            return new BinderTypeModelBinder(typeof(MoneyModelBinder));
        }
        return null;
    }
}
