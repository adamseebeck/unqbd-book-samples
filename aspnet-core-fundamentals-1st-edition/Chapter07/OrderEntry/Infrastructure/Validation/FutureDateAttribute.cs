public class FutureDateAttribute : ValidationAttribute, IClientModelValidator
{
    public FutureDateAttribute() : base("Delivery date must be in the future") { }

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is DateTime date && date <= DateTime.Now)
        {
            return new ValidationResult(ErrorMessage);
        }
        return ValidationResult.Success;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-futuredate"] = ErrorMessageString;
    }
}
