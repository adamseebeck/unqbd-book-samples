public interface IReservationService
{
    Task<ReservationResponse> ReserveAsync(
        ReservationRequest request,
        CancellationToken cancellationToken = default);
}
