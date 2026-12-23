namespace WarehouseApi.Configuration;

public class WarehouseFeatureOptions
{
    public bool EnableRealTimeInventory { get; set; }
    public int DefaultPageSize { get; set; } = 20;
    public int MaxPageSize { get; set; } = 100;
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
}
