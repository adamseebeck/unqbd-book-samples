public class MoneyModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        return context.Metadata.ModelType == typeof(Money)
            ? new BinderTypeModelBinder(typeof(MoneyModelBinder))
            : null;
    }
}
