public class ReservationResult
{
    public bool IsSuccess { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;

    public static ReservationResult Success() => new() { IsSuccess = true };
    public static ReservationResult Failure(string message) =>
        new() { IsSuccess = false, ErrorMessage = message };
}
