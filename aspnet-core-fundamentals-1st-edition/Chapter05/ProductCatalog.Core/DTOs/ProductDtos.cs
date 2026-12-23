using System.ComponentModel.DataAnnotations;

namespace ProductCatalog.Core.DTOs;

public record ProductDto(
    int Id,
    string Name,
    decimal Price,
    string Sku);

public class CreateProductRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }

    [Required]
    [RegularExpression(@"^[A-Z]{3}-\d{4}$",
        ErrorMessage = "SKU must match format ABC-1234")]
    public string Sku { get; set; } = string.Empty;
}

public class UpdateProductRequest
{
    [StringLength(100, MinimumLength = 1)]
    public string? Name { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal? Price { get; set; }
}
