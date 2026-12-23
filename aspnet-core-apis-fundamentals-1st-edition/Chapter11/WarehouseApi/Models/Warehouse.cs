public class Warehouse
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    public OperationalStatus Status { get; set; }
    public bool IsActive { get; set; }
}
