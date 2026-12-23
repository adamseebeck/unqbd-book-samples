public class RateLimitOptions
{
    public int OrderWindowSeconds { get; set; } = 60;
    public int OrderMaxRequests { get; set; } = 10;
}
