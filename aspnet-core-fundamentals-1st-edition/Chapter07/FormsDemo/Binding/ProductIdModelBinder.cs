public readonly record struct ProductId(int Value);

public class ProductIdModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (value.FirstValue != null && int.TryParse(value.FirstValue, out var id))
        {
            bindingContext.Result = ModelBindingResult.Success(new ProductId(id));
        }
        else
        {
            bindingContext.ModelState.AddModelError(bindingContext.ModelName, "Invalid product ID");
        }
        return Task.CompletedTask;
    }
}
