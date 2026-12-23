public interface IFulfillmentJobQueue
{
    int Count { get; }
    ValueTask EnqueueAsync(FulfillmentJob job, CancellationToken ct = default);
    ValueTask<FulfillmentJob> DequeueAsync(CancellationToken ct = default);
}
