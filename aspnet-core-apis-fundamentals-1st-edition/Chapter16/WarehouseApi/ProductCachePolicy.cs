using Microsoft.AspNetCore.OutputCaching;

public static class ProductCachePolicy
{
    public static void Apply(OutputCachePolicyBuilder policy)
    {
        policy.Expire(TimeSpan.FromMinutes(5));
        policy.Tag("products");
        policy.SetVaryByQuery(new[] { "search", "category", "page" });
    }
}
