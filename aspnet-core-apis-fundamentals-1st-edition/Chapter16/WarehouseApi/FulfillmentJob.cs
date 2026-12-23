public class FulfillmentJob
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string JobType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
