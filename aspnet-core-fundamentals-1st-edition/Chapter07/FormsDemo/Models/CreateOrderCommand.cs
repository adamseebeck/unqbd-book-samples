public class CreateOrderCommand
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }
}
