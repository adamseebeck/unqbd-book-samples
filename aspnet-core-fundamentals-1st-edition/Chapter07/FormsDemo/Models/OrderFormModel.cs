public class OrderFormModel : IValidatableObject
{
    public string CustomerEmail { get; set; } = string.Empty;

    public List<LineItemModel> LineItems { get; set; } = new();

    [Required]
    public DateTime? DeliveryDate { get; set; }

    [Required]
    public DateTime? OrderDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DeliveryDate <= OrderDate)
        {
            yield return new ValidationResult(
                "Delivery date must be after order date",
                new[] { nameof(DeliveryDate) });
        }
    }
}
