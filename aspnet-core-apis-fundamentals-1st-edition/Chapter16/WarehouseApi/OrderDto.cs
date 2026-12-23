using System.ComponentModel.DataAnnotations;

public class OrderDto
{
    public Guid Id { get; set; }
    public string CustomerReference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
}
