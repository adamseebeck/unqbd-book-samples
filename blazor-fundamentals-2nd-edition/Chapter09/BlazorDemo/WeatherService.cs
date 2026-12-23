public class WeatherService
{
    private static readonly string[] Forecasts = new[]
    {
        "Sunny", "Cloudy", "Rainy", "Windy", "Stormy"
    };

    private readonly Random random = new();

    public string GetForecast()
    {
        return Forecasts[random.Next(Forecasts.Length)];
    }
}
