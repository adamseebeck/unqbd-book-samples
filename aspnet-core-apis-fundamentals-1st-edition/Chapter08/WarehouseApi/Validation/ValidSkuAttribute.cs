using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

public class ValidSkuAttribute : ValidationAttribute
{
    private static readonly Regex SkuPattern = new Regex(
        @"^[A-Z]{3}\d{4}$",
        RegexOptions.Compiled);

    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is not string sku || string.IsNullOrWhiteSpace(sku))
        {
            return new ValidationResult("SKU is required.");
        }

        if (!SkuPattern.IsMatch(sku))
        {
            return new ValidationResult(
                "SKU must be three uppercase letters and four digits (e.g., ABC1234).");
        }

        return ValidationResult.Success;
    }
}
