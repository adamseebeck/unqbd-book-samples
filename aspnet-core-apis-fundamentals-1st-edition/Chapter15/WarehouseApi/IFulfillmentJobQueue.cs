public interface IFulfillmentJobQueue
{
    ValueTask EnqueueAsync(FulfillmentJob job, CancellationToken cancellationToken = default);
    ValueTask<FulfillmentJob> DequeueAsync(CancellationToken cancellationToken = default);
}
