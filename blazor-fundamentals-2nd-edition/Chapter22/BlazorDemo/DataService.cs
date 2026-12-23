public class DataService
{
    private readonly ILogger<DataService> _logger;

    public DataService(ILogger<DataService> logger)
    {
        _logger = logger;
    }

    public void LoadData()
    {
        _logger.LogDebug("Loading data at {Time}", DateTime.UtcNow);
    }

    public void SimulateError()
    {
        try
        {
            throw new InvalidOperationException("Data failed to load");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while loading data");
        }
    }
}
