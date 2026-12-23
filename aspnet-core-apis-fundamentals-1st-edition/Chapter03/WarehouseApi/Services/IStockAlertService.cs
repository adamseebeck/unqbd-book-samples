public interface IStockAlertService
{
    Task SendAlertAsync(string message);
}
