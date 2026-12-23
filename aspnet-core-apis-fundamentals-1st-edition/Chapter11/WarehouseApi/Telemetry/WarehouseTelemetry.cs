using System.Diagnostics;

public static class WarehouseTelemetry
{
    public static readonly ActivitySource Source = new("Warehouse.Inventory");

    public static class ActivityNames
    {
        public const string ReserveStock = "ReserveStock";
        public const string QueryStock = "QueryStock";
    }

    public static class Tags
    {
        public const string Sku = "sku";
        public const string Warehouse = "warehouse";
        public const string Quantity = "quantity";
        public const string RetryCount = "retry.count";
    }
}
