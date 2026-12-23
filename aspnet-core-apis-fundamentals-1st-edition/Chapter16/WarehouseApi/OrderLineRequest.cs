using System.ComponentModel.DataAnnotations;

public class OrderLineRequest
{
    public string ProductSku { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
