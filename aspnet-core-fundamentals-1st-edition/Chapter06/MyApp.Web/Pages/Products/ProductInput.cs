using System.ComponentModel.DataAnnotations;

namespace MyApp.Web.Pages.Products;

public class ProductInput
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, 100000)]
    public decimal Price { get; set; }
}
