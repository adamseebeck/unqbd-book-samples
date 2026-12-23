using System.ComponentModel.DataAnnotations;

public class ValidReasonCodeAttribute : ValidationAttribute
{
    private static readonly string[] ValidCodes =
    {
        "RECEIPT", "DAMAGE", "CORRECTION", "CYCLE_COUNT", "RETURN"
    };

    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is not string code || string.IsNullOrWhiteSpace(code))
        {
            return new ValidationResult("Reason code is required.");
        }

        if (!ValidCodes.Contains(code.ToUpperInvariant()))
        {
            return new ValidationResult(
                $"Reason code must be one of: {string.Join(", ", ValidCodes)}.");
        }

        return ValidationResult.Success;
    }
}
