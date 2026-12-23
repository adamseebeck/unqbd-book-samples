using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.API.Models;

public class ProductFilterRequest
{
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? SearchTerm { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class UpdateProductRequest
{
    public int Id { get; set; }
    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Description { get; set; }
    [Range(typeof(decimal), "0", "99999999")]
    public decimal Price { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
