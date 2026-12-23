using Microsoft.EntityFrameworkCore;

public class Product
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal UnitPrice { get; set; }
    public bool IsActive { get; set; }
}
