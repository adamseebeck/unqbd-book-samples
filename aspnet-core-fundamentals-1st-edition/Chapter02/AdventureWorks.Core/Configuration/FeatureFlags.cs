using System.ComponentModel.DataAnnotations;

namespace AdventureWorks.Core.Configuration;

public class FeatureFlags
{
    public bool EnableNewCheckout { get; set; }

    [Range(1, 500)]
    public int MaxOrderItems { get; set; }

    [Required, MinLength(1)]
    public string[] SupportedCurrencies { get; set; } = Array.Empty<string>();
}
